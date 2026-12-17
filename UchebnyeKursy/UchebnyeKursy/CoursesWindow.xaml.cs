
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class CoursesWindow : Window
    {
        private readonly string connectionString = GetConnectionString();

        private static string GetConnectionString()
        {
            foreach (ConnectionStringSettings item
                     in ConfigurationManager.ConnectionStrings)
            {
                if (item.ConnectionString.Contains("Initial Catalog=user50_db"))
                {
                    return item.ConnectionString;
                }
            }

            throw new Exception(
                "Строка подключения к базе user50_db не найдена в App.config.");
        }

        private int selectedCourseId = 0;

        public CoursesWindow()
        {
            InitializeComponent();

            LoadSubjects();
            LoadClasses();
            LoadTeachers();
            LoadCourses();
        }

        // Загрузка предметов
        private void LoadSubjects()
        {
            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            {
                string query = "SELECT Id, Name FROM Subjects ORDER BY Name";

                SqlDataAdapter adapter =
                    new SqlDataAdapter(query, connection);

                DataTable table = new DataTable();
                adapter.Fill(table);

                SubjectComboBox.ItemsSource = table.DefaultView;
            }
        }

        // Загрузка классов
        private void LoadClasses()
        {
            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            {
                string query = "SELECT Id, Name FROM Classes ORDER BY Name";

                SqlDataAdapter adapter =
                    new SqlDataAdapter(query, connection);

                DataTable table = new DataTable();
                adapter.Fill(table);

                ClassComboBox.ItemsSource = table.DefaultView;
            }
        }

        // Загрузка активных преподавателей
        private void LoadTeachers()
        {
            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            {
                string query = @"
                    SELECT Id, FullName
                    FROM Users5
                    WHERE Role = N'Teacher'
                      AND IsActive = 1
                    ORDER BY FullName";

                SqlDataAdapter adapter =
                    new SqlDataAdapter(query, connection);

                DataTable table = new DataTable();
                adapter.Fill(table);

                TeacherComboBox.ItemsSource = table.DefaultView;
            }
        }

        // Загрузка курсов
        private void LoadCourses()
        {
            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        SELECT
                            c.Id,
                            c.Name,
                            s.Name AS SubjectName,
                            cl.Name AS ClassName,
                            u.FullName AS TeacherName
                        FROM Courses c
                        INNER JOIN Subjects s
                            ON c.SubjectId = s.Id
                        INNER JOIN Classes cl
                            ON c.ClassId = cl.Id
                        INNER JOIN Users5 u
                            ON c.TeacherId = u.Id
                        ORDER BY c.Id";

                    SqlDataAdapter adapter =
                        new SqlDataAdapter(query, connection);

                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    CoursesDataGrid.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки курсов: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Добавление курса
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
                return;

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        INSERT INTO Courses
                            (Name, SubjectId, ClassId, TeacherId)
                        VALUES
                            (@Name, @SubjectId, @ClassId, @TeacherId)";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    AddParameters(command);

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Курс успешно добавлен!");

                ClearFields();
                LoadCourses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления курса: " + ex.Message);
            }
        }

        // Редактирование курса
        private void Update_Click(object sender, RoutedEventArgs e)
        {
            if (selectedCourseId == 0)
            {
                MessageBox.Show("Сначала выберите курс в таблице.");
                return;
            }

            if (!ValidateFields())
                return;

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        UPDATE Courses
                        SET Name = @Name,
                            SubjectId = @SubjectId,
                            ClassId = @ClassId,
                            TeacherId = @TeacherId
                        WHERE Id = @Id";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    AddParameters(command);

                    command.Parameters.AddWithValue(
                        "@Id", selectedCourseId);

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Данные курса обновлены!");

                ClearFields();
                LoadCourses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения курса: " + ex.Message);
            }
        }

        // Удаление курса
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedCourseId == 0)
            {
                MessageBox.Show("Сначала выберите курс в таблице.");
                return;
            }

            if (MessageBox.Show(
                    "Вы действительно хотите удалить выбранный курс?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Проверяем наличие записей учеников на курс
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Enrollments
                        WHERE CourseId = @Id";

                    SqlCommand checkCommand =
                        new SqlCommand(checkQuery, connection);

                    checkCommand.Parameters.AddWithValue(
                        "@Id", selectedCourseId);

                    int enrollmentCount =
                        Convert.ToInt32(checkCommand.ExecuteScalar());

                    if (enrollmentCount > 0)
                    {
                        MessageBox.Show(
                            "Нельзя удалить этот курс: на него уже записаны ученики.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    string deleteQuery =
                        "DELETE FROM Courses WHERE Id = @Id";

                    SqlCommand deleteCommand =
                        new SqlCommand(deleteQuery, connection);

                    deleteCommand.Parameters.AddWithValue(
                        "@Id", selectedCourseId);

                    deleteCommand.ExecuteNonQuery();
                }

                MessageBox.Show("Курс успешно удалён.");

                ClearFields();
                LoadCourses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления курса: " + ex.Message);
            }
        }

        // Выбор курса в таблице
        private void CoursesDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                CoursesDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedCourseId = Convert.ToInt32(row["Id"]);

            CourseNameTextBox.Text =
                row["Name"].ToString();

            // Находим ID предмета
            SelectComboItem(
                SubjectComboBox,
                "Name",
                row["SubjectName"].ToString());

            // Находим ID класса
            SelectComboItem(
                ClassComboBox,
                "Name",
                row["ClassName"].ToString());

            // Находим ID преподавателя
            SelectComboItem(
                TeacherComboBox,
                "FullName",
                row["TeacherName"].ToString());
        }

        private void SelectComboItem(
            ComboBox comboBox,
            string columnName,
            string value)
        {
            foreach (DataRowView item in comboBox.Items)
            {
                if (item[columnName].ToString() == value)
                {
                    comboBox.SelectedValue = item["Id"];
                    return;
                }
            }

            comboBox.SelectedIndex = -1;
        }

        // Проверка заполнения полей
        private bool ValidateFields()
        {
            if (string.IsNullOrWhiteSpace(CourseNameTextBox.Text))
            {
                MessageBox.Show("Введите название курса.");
                return false;
            }

            if (SubjectComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите предмет.");
                return false;
            }

            if (ClassComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите класс.");
                return false;
            }

            if (TeacherComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите преподавателя.");
                return false;
            }

            return true;
        }

        // Общие параметры SQL-команды
        private void AddParameters(SqlCommand command)
        {
            command.Parameters.AddWithValue(
                "@Name", CourseNameTextBox.Text.Trim());

            command.Parameters.AddWithValue(
                "@SubjectId", SubjectComboBox.SelectedValue);

            command.Parameters.AddWithValue(
                "@ClassId", ClassComboBox.SelectedValue);

            command.Parameters.AddWithValue(
                "@TeacherId", TeacherComboBox.SelectedValue);
        }

        // Очистка полей
        private void ClearFields()
        {
            selectedCourseId = 0;

            CourseNameTextBox.Clear();

            SubjectComboBox.SelectedIndex = -1;
            ClassComboBox.SelectedIndex = -1;
            TeacherComboBox.SelectedIndex = -1;

            CoursesDataGrid.SelectedItem = null;
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadSubjects();
            LoadClasses();
            LoadTeachers();
            LoadCourses();

            ClearFields();
        }
    }
}
