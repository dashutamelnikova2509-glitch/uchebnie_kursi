
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class LessonsWindow : Window
    {
        private readonly int teacherId;
        private readonly int courseId;
        private readonly string courseName;

        private int selectedLessonId = 0;

        public LessonsWindow(int teacherId, int courseId, string courseName)
        {
            InitializeComponent();

            this.teacherId = teacherId;
            this.courseId = courseId;
            this.courseName = courseName;

            CourseTitle.Text = "Курс: " + courseName;

            if (!CheckCourseAccess())
            {
                MessageBox.Show(
                    "У вас нет доступа к этому курсу.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                Close();
                return;
            }

            LoadLessons();
        }

        // Проверяем, что курс принадлежит текущему преподавателю
        private bool CheckCourseAccess()
        {
            using (SqlConnection connection = Database.GetConnection())
            {
                connection.Open();
                string query = @"
                    SELECT COUNT(*)
                    FROM Courses
                    WHERE Id = @CourseId
                      AND TeacherId = @TeacherId";

                using (SqlCommand command =
                       new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@CourseId", SqlDbType.Int).Value = courseId;

                    command.Parameters.Add(
                        "@TeacherId", SqlDbType.Int).Value = teacherId;

                    return Convert.ToInt32(command.ExecuteScalar()) > 0;
                }
            }
        }

        // Загружаем уроки выбранного курса
        private void LoadLessons()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();
                    string query = @"
                        SELECT
                            l.Id,
                            l.Name,
                            l.Content
                        FROM Lessons l
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        WHERE l.CourseId = @CourseId
                          AND c.TeacherId = @TeacherId
                        ORDER BY l.Id";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        SqlDataAdapter adapter =
                            new SqlDataAdapter(command);

                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        LessonsDataGrid.ItemsSource = table.DefaultView;
                    }
                }

                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки уроков: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Добавление урока
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();
            string content = ContentTextBox.Text.Trim();

            if (name == "")
            {
                MessageBox.Show(
                    "Введите название урока.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();
                    string query = @"
                        INSERT INTO Lessons (CourseId, Name, Content)
                        SELECT @CourseId, @Name, @Content
                        WHERE EXISTS (
                            SELECT 1
                            FROM Courses
                            WHERE Id = @CourseId
                              AND TeacherId = @TeacherId
                        )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        command.Parameters.Add(
                            "@Name", SqlDbType.NVarChar, 150).Value = name;

                        command.Parameters.Add(
                            "@Content", SqlDbType.NVarChar, -1).Value =
                            content;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Не удалось добавить урок. Проверьте доступ к курсу.",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Урок успешно добавлен!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadLessons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления урока: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор урока из списка
        private void LessonsDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                LessonsDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedLessonId = Convert.ToInt32(row["Id"]);

            NameTextBox.Text = row["Name"].ToString();

            ContentTextBox.Text =
                row["Content"] == DBNull.Value
                ? ""
                : row["Content"].ToString();
        }

        // Редактирование урока
        private void Update_Click(object sender, RoutedEventArgs e)
        {
            if (selectedLessonId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите урок из списка.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string name = NameTextBox.Text.Trim();
            string content = ContentTextBox.Text.Trim();

            if (name == "")
            {
                MessageBox.Show(
                    "Введите название урока.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();
                    string query = @"
                        UPDATE Lessons
                        SET Name = @Name,
                            Content = @Content
                        WHERE Id = @LessonId
                          AND CourseId = @CourseId
                          AND EXISTS (
                              SELECT 1
                              FROM Courses
                              WHERE Id = @CourseId
                                AND TeacherId = @TeacherId
                          )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@Name", SqlDbType.NVarChar, 150).Value = name;

                        command.Parameters.Add(
                            "@Content", SqlDbType.NVarChar, -1).Value =
                            content;

                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value =
                            selectedLessonId;

                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Урок не найден или у вас нет доступа.",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Изменения сохранены!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadLessons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения урока: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Удаление урока
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedLessonId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите урок из списка.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Вы действительно хотите удалить выбранный урок?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    // Не разрешаем удалять урок, если к нему привязаны задания
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Tasks
                        WHERE LessonId = @LessonId";

                    using (SqlCommand checkCommand =
                           new SqlCommand(checkQuery, connection))
                    {
                        connection.Open();
                        checkCommand.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value =
                            selectedLessonId;

                        int taskCount =
                            Convert.ToInt32(checkCommand.ExecuteScalar());

                        if (taskCount > 0)
                        {
                            MessageBox.Show(
                                "Нельзя удалить этот урок: к нему уже добавлены задания.",
                                "Удаление невозможно",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string query = @"
                        DELETE FROM Lessons
                        WHERE Id = @LessonId
                          AND CourseId = @CourseId
                          AND EXISTS (
                              SELECT 1
                              FROM Courses
                              WHERE Id = @CourseId
                                AND TeacherId = @TeacherId
                          )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value =
                            selectedLessonId;

                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Не удалось удалить урок.",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Урок удалён.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadLessons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления урока: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Очистка полей
        private void ClearFields()
        {
            selectedLessonId = 0;

            NameTextBox.Clear();
            ContentTextBox.Clear();

            LessonsDataGrid.SelectedItem = null;
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Открытие заданий выбранного урока
        private void Tasks_Click(object sender, RoutedEventArgs e)
        {
            if (selectedLessonId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите урок из списка.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            string lessonName = NameTextBox.Text.Trim();

            TasksWindow window = new TasksWindow(
                teacherId,
                courseId,
                selectedLessonId,
                lessonName);

            window.ShowDialog();
        }
    }
}
