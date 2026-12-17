
using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace UchebnyeKursy
{
    public partial class TeacherAnswersWindow : Window
    {
        private readonly int _teacherId;
        private int? _selectedAnswerId;

        public TeacherAnswersWindow(int teacherId)
        {
            InitializeComponent();

            _teacherId = teacherId;

            LoadAnswers();
        }

        // Загрузка ответов только по курсам текущего преподавателя
        private void LoadAnswers()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            a.Id AS AnswerId,
                            t.Name AS TaskName,
                            u.FullName AS StudentName,
                            a.SubmittedAt,
                            a.Text AS AnswerText,
                            CASE
                                WHEN a.GradeId IS NULL THEN N'На проверке'
                                ELSE N'Проверено'
                            END AS Status
                        FROM Answers a
                        INNER JOIN Tasks t ON a.TaskId = t.Id
                        INNER JOIN Lessons l ON t.LessonId = l.Id
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        INNER JOIN Users5 u ON a.StudentId = u.Id
                        WHERE c.TeacherId = @TeacherId
                        ORDER BY a.SubmittedAt DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@TeacherId", SqlDbType.Int)
                            .Value = _teacherId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(table);
                        }

                        AnswersGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки ответов: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор ответа

        private void AnswersGrid_SelectionChanged(
            object sender,
            System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (AnswersGrid.SelectedItem is DataRowView row)
            {
                _selectedAnswerId = Convert.ToInt32(row["AnswerId"]);

                AnswerTextBox.Text = row["AnswerText"] == DBNull.Value
                    ? ""
                    : row["AnswerText"].ToString();

                LoadFiles(_selectedAnswerId.Value);
                LoadGrade(_selectedAnswerId.Value);
            }
            else
            {
                _selectedAnswerId = null;
                AnswerTextBox.Clear();
                FilesGrid.ItemsSource = null;

                ValueBox.Clear();
                PointsBox.Clear();
                CommentBox.Clear();
            }
        }


        // Загрузка файлов выбранного ответа
        private void LoadFiles(int answerId)
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            af.Id,
                            af.FileName,
                            af.ContentType
                        FROM AnswerFiles af
                        INNER JOIN Answers a ON af.AnswerId = a.Id
                        INNER JOIN Tasks t ON a.TaskId = t.Id
                        INNER JOIN Lessons l ON t.LessonId = l.Id
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        WHERE af.AnswerId = @AnswerId
                          AND c.TeacherId = @TeacherId
                        ORDER BY af.UploadedAt";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@AnswerId", SqlDbType.Int)
                            .Value = answerId;

                        command.Parameters.Add("@TeacherId", SqlDbType.Int)
                            .Value = _teacherId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(table);
                        }

                        FilesGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки файлов: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Скачивание выбранного файла

        private void DownloadFile_Click(object sender, RoutedEventArgs e)
        {
            DataRowView row = FilesGrid.SelectedItem as DataRowView;

            if (row == null)
            {
                MessageBox.Show("Сначала выберите файл.");
                return;
            }

            int fileId = Convert.ToInt32(row["Id"]);

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                SELECT af.FileName, af.FileData
                FROM AnswerFiles af
                INNER JOIN Answers a ON af.AnswerId = a.Id
                INNER JOIN Tasks t ON a.TaskId = t.Id
                INNER JOIN Lessons l ON t.LessonId = l.Id
                INNER JOIN Courses c ON l.CourseId = c.Id
                WHERE af.Id = @FileId
                  AND c.TeacherId = @TeacherId";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@FileId", SqlDbType.Int)
                            .Value = fileId;

                        command.Parameters.Add("@TeacherId", SqlDbType.Int)
                            .Value = _teacherId;

                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                MessageBox.Show("Файл не найден или у вас нет доступа.");
                                return;
                            }

                            string fileName = Path.GetFileName(
                                reader["FileName"].ToString());

                            byte[] fileData = (byte[])reader["FileData"];

                            SaveFileDialog dialog = new SaveFileDialog
                            {
                                FileName = fileName,
                                Title = "Сохранить файл ученика",
                                Filter = "Все файлы (*.*)|*.*"
                            };

                            if (dialog.ShowDialog() == true)
                            {
                                File.WriteAllBytes(dialog.FileName, fileData);

                                MessageBox.Show(
                                    "Файл успешно сохранён.",
                                    "Готово",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка скачивания файла: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadGrade(int answerId)
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                SELECT
                    g.Value,
                    g.Points,
                    g.Comment
                FROM Answers a
                INNER JOIN Tasks t ON a.TaskId = t.Id
                INNER JOIN Lessons l ON t.LessonId = l.Id
                INNER JOIN Courses c ON l.CourseId = c.Id
                LEFT JOIN Grades g ON a.GradeId = g.Id
                WHERE a.Id = @AnswerId
                  AND c.TeacherId = @TeacherId";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@AnswerId", SqlDbType.Int)
                            .Value = answerId;

                        command.Parameters.Add("@TeacherId", SqlDbType.Int)
                            .Value = _teacherId;

                        connection.Open();

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read() && reader["Value"] != DBNull.Value)
                            {
                                ValueBox.Text = reader["Value"].ToString();
                                PointsBox.Text = reader["Points"].ToString();

                                CommentBox.Text = reader["Comment"] == DBNull.Value
                                    ? ""
                                    : reader["Comment"].ToString();
                            }
                            else
                            {
                                ValueBox.Clear();
                                PointsBox.Clear();
                                CommentBox.Clear();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки оценки: " + ex.Message);
            }
        }

        private void SaveGrade_Click(object sender, RoutedEventArgs e)
        {
            if (!_selectedAnswerId.HasValue)
            {
                MessageBox.Show("Сначала выберите ответ ученика.");
                return;
            }

            int value;
            int points;

            if (!int.TryParse(ValueBox.Text, out value))
            {
                MessageBox.Show("Введите целочисленную оценку.");
                return;
            }

            if (!int.TryParse(PointsBox.Text, out points) || points < 0)
            {
                MessageBox.Show("Введите корректное количество баллов.");
                return;
            }

            string comment = CommentBox.Text.Trim();

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    using (SqlTransaction transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            int? gradeId = null;

                            string checkQuery = @"
                        SELECT a.GradeId
                        FROM Answers a
                        INNER JOIN Tasks t ON a.TaskId = t.Id
                        INNER JOIN Lessons l ON t.LessonId = l.Id
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        WHERE a.Id = @AnswerId
                          AND c.TeacherId = @TeacherId";

                            using (SqlCommand checkCommand =
                                   new SqlCommand(checkQuery, connection, transaction))
                            {
                                checkCommand.Parameters.Add("@AnswerId", SqlDbType.Int)
                                    .Value = _selectedAnswerId.Value;

                                checkCommand.Parameters.Add("@TeacherId", SqlDbType.Int)
                                    .Value = _teacherId;

                                object result = checkCommand.ExecuteScalar();

                                if (result == null || result == DBNull.Value)
                                {
                                    if (result == null)
                                    {
                                        throw new Exception(
                                            "Ответ не найден или у вас нет доступа.");
                                    }
                                }
                                else
                                {
                                    gradeId = Convert.ToInt32(result);
                                }
                            }

                            if (gradeId.HasValue)
                            {
                                string updateQuery = @"
                            UPDATE Grades
                            SET Value = @Value,
                                Points = @Points,
                                Comment = @Comment,
                                GradedAt = SYSDATETIME()
                            WHERE Id = @GradeId
                              AND TeacherId = @TeacherId";

                                using (SqlCommand updateCommand =
                                       new SqlCommand(updateQuery, connection, transaction))
                                {
                                    updateCommand.Parameters.Add("@Value", SqlDbType.Int)
                                        .Value = value;

                                    updateCommand.Parameters.Add("@Points", SqlDbType.Int)
                                        .Value = points;

                                    updateCommand.Parameters.Add("@Comment", SqlDbType.NVarChar, -1)
                                        .Value = comment;

                                    updateCommand.Parameters.Add("@GradeId", SqlDbType.Int)
                                        .Value = gradeId.Value;

                                    updateCommand.Parameters.Add("@TeacherId", SqlDbType.Int)
                                        .Value = _teacherId;

                                    int updated = updateCommand.ExecuteNonQuery();

                                    if (updated == 0)
                                    {
                                        throw new Exception(
                                            "Не удалось обновить оценку. Проверьте принадлежность оценки преподавателю.");
                                    }
                                }
                            }
                            else
                            {
                                string insertQuery = @"
                            INSERT INTO Grades
                                (TeacherId, Value, Points, Comment, GradedAt)
                            VALUES
                                (@TeacherId, @Value, @Points, @Comment, SYSDATETIME());

                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                                using (SqlCommand insertCommand =
                                       new SqlCommand(insertQuery, connection, transaction))
                                {
                                    insertCommand.Parameters.Add("@TeacherId", SqlDbType.Int)
                                        .Value = _teacherId;

                                    insertCommand.Parameters.Add("@Value", SqlDbType.Int)
                                        .Value = value;

                                    insertCommand.Parameters.Add("@Points", SqlDbType.Int)
                                        .Value = points;

                                    insertCommand.Parameters.Add("@Comment", SqlDbType.NVarChar, -1)
                                        .Value = comment;

                                    int newGradeId = Convert.ToInt32(
                                        insertCommand.ExecuteScalar());

                                    string linkQuery = @"
                                UPDATE Answers
                                SET GradeId = @GradeId
                                WHERE Id = @AnswerId";

                                    using (SqlCommand linkCommand =
                                           new SqlCommand(linkQuery, connection, transaction))
                                    {
                                        linkCommand.Parameters.Add("@GradeId", SqlDbType.Int)
                                            .Value = newGradeId;

                                        linkCommand.Parameters.Add("@AnswerId", SqlDbType.Int)
                                            .Value = _selectedAnswerId.Value;

                                        linkCommand.ExecuteNonQuery();
                                    }
                                }
                            }

                            transaction.Commit();

                            MessageBox.Show(
                                "Оценка успешно сохранена.",
                                "Готово",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                            LoadAnswers();
                            LoadGrade(_selectedAnswerId.Value);
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения оценки: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
