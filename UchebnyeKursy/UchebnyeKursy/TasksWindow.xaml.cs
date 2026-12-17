
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class TasksWindow : Window
    {
        private readonly int teacherId;
        private readonly int courseId;
        private readonly int lessonId;
        private readonly string lessonName;

        private int selectedTaskId = 0;

        public TasksWindow(
            int teacherId,
            int courseId,
            int lessonId,
            string lessonName)
        {
            InitializeComponent();

            this.teacherId = teacherId;
            this.courseId = courseId;
            this.lessonId = lessonId;
            this.lessonName = lessonName;

            LessonTitle.Text = "Урок: " + lessonName;

            if (!CheckAccess())
            {
                MessageBox.Show(
                    "У вас нет доступа к этому уроку.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                Close();
                return;
            }

            LoadTasks();
        }

        // Проверка доступа преподавателя к уроку
        private bool CheckAccess()
        {
            using (SqlConnection connection = Database.GetConnection())
            {
                connection.Open();

                string query = @"
                    SELECT COUNT(*)
                    FROM Lessons l
                    INNER JOIN Courses c ON l.CourseId = c.Id
                    WHERE l.Id = @LessonId
                      AND l.CourseId = @CourseId
                      AND c.TeacherId = @TeacherId";

                using (SqlCommand command =
                       new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@LessonId", SqlDbType.Int).Value = lessonId;

                    command.Parameters.Add(
                        "@CourseId", SqlDbType.Int).Value = courseId;

                    command.Parameters.Add(
                        "@TeacherId", SqlDbType.Int).Value = teacherId;

                    return Convert.ToInt32(command.ExecuteScalar()) > 0;
                }
            }
        }

        // Загрузка заданий выбранного урока
        private void LoadTasks()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            Id,
                            Name,
                            Text,
                            DueDate
                        FROM Tasks
                        WHERE LessonId = @LessonId
                        ORDER BY Id";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value = lessonId;

                        SqlDataAdapter adapter =
                            new SqlDataAdapter(command);

                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        TasksDataGrid.ItemsSource = table.DefaultView;
                    }
                }

                ClearFields();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки заданий: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Проверка названия и даты
        private bool ValidateFields(
            out string name,
            out string description,
            out DateTime dueDate)
        {
            name = NameTextBox.Text.Trim();
            description = TextTextBox.Text.Trim();
            dueDate = DateTime.MinValue;

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Введите название задания.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (name.Length > 150)
            {
                MessageBox.Show(
                    "Название задания не должно превышать 150 символов.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            if (DueDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Выберите срок выполнения.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            TimeSpan time;

            if (!TimeSpan.TryParseExact(
                DueTimeTextBox.Text.Trim(),
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out time))
            {
                MessageBox.Show(
                    "Введите время в формате ЧЧ:ММ, например 18:30.",
                    "Неверное время",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            dueDate = DueDatePicker.SelectedDate.Value.Date + time;

            if (dueDate <= DateTime.Now)
            {
                MessageBox.Show(
                    "Срок выполнения должен быть в будущем.",
                    "Неверная дата",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        // Добавление задания
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            string name;
            string description;
            DateTime dueDate;

            if (!ValidateFields(out name, out description, out dueDate))
                return;

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        INSERT INTO Tasks (LessonId, Name, Text, DueDate)
                        SELECT @LessonId, @Name, @Text, @DueDate
                        WHERE EXISTS (
                            SELECT 1
                            FROM Lessons l
                            INNER JOIN Courses c ON l.CourseId = c.Id
                            WHERE l.Id = @LessonId
                              AND l.CourseId = @CourseId
                              AND c.TeacherId = @TeacherId
                        )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value = lessonId;

                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        command.Parameters.Add(
                            "@Name", SqlDbType.NVarChar, 150).Value = name;

                        command.Parameters.Add(
                            "@Text", SqlDbType.NVarChar, -1).Value =
                            description;

                        command.Parameters.Add(
                            "@DueDate", SqlDbType.DateTime2).Value = dueDate;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Не удалось добавить задание.",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Задание успешно добавлено!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления задания: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор задания
        private void TasksDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                TasksDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedTaskId = Convert.ToInt32(row["Id"]);

            NameTextBox.Text = row["Name"].ToString();

            TextTextBox.Text =
                row["Text"] == DBNull.Value
                ? ""
                : row["Text"].ToString();

            if (row["DueDate"] != DBNull.Value)
            {
                DateTime dueDate = Convert.ToDateTime(row["DueDate"]);

                DueDatePicker.SelectedDate = dueDate.Date;
                DueTimeTextBox.Text = dueDate.ToString("HH:mm");
            }
        }

        // Редактирование задания
        private void Update_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTaskId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите задание из списка.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string name;
            string description;
            DateTime dueDate;

            if (!ValidateFields(out name, out description, out dueDate))
                return;

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        UPDATE Tasks
                        SET Name = @Name,
                            Text = @Text,
                            DueDate = @DueDate
                        WHERE Id = @TaskId
                          AND LessonId = @LessonId
                          AND EXISTS (
                              SELECT 1
                              FROM Lessons l
                              INNER JOIN Courses c ON l.CourseId = c.Id
                              WHERE l.Id = @LessonId
                                AND c.TeacherId = @TeacherId
                          )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@Name", SqlDbType.NVarChar, 150).Value = name;

                        command.Parameters.Add(
                            "@Text", SqlDbType.NVarChar, -1).Value =
                            description;

                        command.Parameters.Add(
                            "@DueDate", SqlDbType.DateTime2).Value = dueDate;

                        command.Parameters.Add(
                            "@TaskId", SqlDbType.Int).Value = selectedTaskId;

                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value = lessonId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Задание не найдено или у вас нет доступа.",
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

                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения задания: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Удаление задания
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedTaskId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите задание из списка.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Вы действительно хотите удалить выбранное задание?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Answers
                        WHERE TaskId = @TaskId";

                    using (SqlCommand checkCommand =
                           new SqlCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.Add(
                            "@TaskId", SqlDbType.Int).Value = selectedTaskId;

                        int answerCount = Convert.ToInt32(
                            checkCommand.ExecuteScalar());

                        if (answerCount > 0)
                        {
                            MessageBox.Show(
                                "Нельзя удалить задание: на него уже есть ответы учеников.",
                                "Удаление невозможно",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string query = @"
                        DELETE FROM Tasks
                        WHERE Id = @TaskId
                          AND LessonId = @LessonId
                          AND EXISTS (
                              SELECT 1
                              FROM Lessons l
                              INNER JOIN Courses c ON l.CourseId = c.Id
                              WHERE l.Id = @LessonId
                                AND c.TeacherId = @TeacherId
                          )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@TaskId", SqlDbType.Int).Value = selectedTaskId;

                        command.Parameters.Add(
                            "@LessonId", SqlDbType.Int).Value = lessonId;

                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value = teacherId;

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Не удалось удалить задание.",
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Задание удалено.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления задания: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Очистка полей
        private void ClearFields()
        {
            selectedTaskId = 0;

            NameTextBox.Clear();
            TextTextBox.Clear();

            DueDatePicker.SelectedDate = null;
            DueTimeTextBox.Text = "23:59";

            TasksDataGrid.SelectedItem = null;
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
