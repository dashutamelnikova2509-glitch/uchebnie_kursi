
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class SubjectsWindow : Window
    {
        private readonly string connectionString = GetConnectionString();

        private int selectedSubjectId = 0;
        private int selectedClassId = 0;

        public SubjectsWindow()
        {
            InitializeComponent();

            LoadSubjects();
            LoadClasses();
        }

        // Получение строки подключения к нужной базе
        private static string GetConnectionString()
        {
            foreach (ConnectionStringSettings item
                     in ConfigurationManager.ConnectionStrings)
            {
                if (item.ConnectionString.Contains(
                    "Initial Catalog=user50_db"))
                {
                    return item.ConnectionString;
                }
            }

            throw new Exception(
                "Строка подключения к базе user50_db не найдена в App.config.");
        }

        // =========================
        // ПРЕДМЕТЫ
        // =========================

        private void LoadSubjects()
        {
            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query =
                        "SELECT Id, Name FROM Subjects ORDER BY Name";

                    SqlDataAdapter adapter =
                        new SqlDataAdapter(query, connection);

                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    SubjectsDataGrid.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки предметов: " + ex.Message);
            }
        }

        private void AddSubject_Click(object sender, RoutedEventArgs e)
        {
            string name = SubjectNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название предмета.");
                return;
            }

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        INSERT INTO Subjects (Name)
                        VALUES (@Name)";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    command.Parameters.Add(
                        "@Name", SqlDbType.NVarChar).Value = name;

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Предмет успешно добавлен.");

                ClearSubjectFields();
                LoadSubjects();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления предмета: " + ex.Message);
            }
        }

        private void UpdateSubject_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSubjectId == 0)
            {
                MessageBox.Show("Сначала выберите предмет в таблице.");
                return;
            }

            string name = SubjectNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название предмета.");
                return;
            }

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        UPDATE Subjects
                        SET Name = @Name
                        WHERE Id = @Id";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    command.Parameters.Add(
                        "@Name", SqlDbType.NVarChar).Value = name;

                    command.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedSubjectId;

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Название предмета изменено.");

                ClearSubjectFields();
                LoadSubjects();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения предмета: " + ex.Message);
            }
        }

        private void DeleteSubject_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSubjectId == 0)
            {
                MessageBox.Show("Сначала выберите предмет в таблице.");
                return;
            }

            if (MessageBox.Show(
                    "Удалить выбранный предмет?",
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

                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Courses
                        WHERE SubjectId = @Id";

                    SqlCommand checkCommand =
                        new SqlCommand(checkQuery, connection);

                    checkCommand.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedSubjectId;

                    int count = Convert.ToInt32(
                        checkCommand.ExecuteScalar());

                    if (count > 0)
                    {
                        MessageBox.Show(
                            "Нельзя удалить предмет: он используется в курсах.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    string deleteQuery =
                        "DELETE FROM Subjects WHERE Id = @Id";

                    SqlCommand deleteCommand =
                        new SqlCommand(deleteQuery, connection);

                    deleteCommand.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedSubjectId;

                    deleteCommand.ExecuteNonQuery();
                }

                MessageBox.Show("Предмет успешно удалён.");

                ClearSubjectFields();
                LoadSubjects();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления предмета: " + ex.Message);
            }
        }

        private void SubjectsDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                SubjectsDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedSubjectId = Convert.ToInt32(row["Id"]);
            SubjectNameTextBox.Text = row["Name"].ToString();
        }

        private void ClearSubject_Click(object sender, RoutedEventArgs e)
        {
            ClearSubjectFields();
        }

        private void ClearSubjectFields()
        {
            selectedSubjectId = 0;
            SubjectNameTextBox.Clear();
            SubjectsDataGrid.SelectedItem = null;
        }

        private void RefreshSubjects_Click(
            object sender, RoutedEventArgs e)
        {
            ClearSubjectFields();
            LoadSubjects();
        }

        // =========================
        // КЛАССЫ
        // =========================

        private void LoadClasses()
        {
            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query =
                        "SELECT Id, Name FROM Classes ORDER BY Name";

                    SqlDataAdapter adapter =
                        new SqlDataAdapter(query, connection);

                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    ClassesDataGrid.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки классов: " + ex.Message);
            }
        }

        private void AddClass_Click(object sender, RoutedEventArgs e)
        {
            string name = ClassNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название класса.");
                return;
            }

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        INSERT INTO Classes (Name)
                        VALUES (@Name)";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    command.Parameters.Add(
                        "@Name", SqlDbType.NVarChar).Value = name;

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Класс успешно добавлен.");

                ClearClassFields();
                LoadClasses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка добавления класса: " + ex.Message);
            }
        }

        private void UpdateClass_Click(object sender, RoutedEventArgs e)
        {
            if (selectedClassId == 0)
            {
                MessageBox.Show("Сначала выберите класс в таблице.");
                return;
            }

            string name = ClassNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название класса.");
                return;
            }

            try
            {
                using (SqlConnection connection =
                       new SqlConnection(connectionString))
                {
                    string query = @"
                        UPDATE Classes
                        SET Name = @Name
                        WHERE Id = @Id";

                    SqlCommand command =
                        new SqlCommand(query, connection);

                    command.Parameters.Add(
                        "@Name", SqlDbType.NVarChar).Value = name;

                    command.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedClassId;

                    connection.Open();
                    command.ExecuteNonQuery();
                }

                MessageBox.Show("Название класса изменено.");

                ClearClassFields();
                LoadClasses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения класса: " + ex.Message);
            }
        }

        private void DeleteClass_Click(object sender, RoutedEventArgs e)
        {
            if (selectedClassId == 0)
            {
                MessageBox.Show("Сначала выберите класс в таблице.");
                return;
            }

            if (MessageBox.Show(
                    "Удалить выбранный класс?",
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

                    // Проверяем, используется ли класс в курсах
                    string checkCoursesQuery = @"
                        SELECT COUNT(*)
                        FROM Courses
                        WHERE ClassId = @Id";

                    SqlCommand checkCoursesCommand =
                        new SqlCommand(checkCoursesQuery, connection);

                    checkCoursesCommand.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedClassId;

                    int coursesCount = Convert.ToInt32(
                        checkCoursesCommand.ExecuteScalar());

                    // Проверяем, привязан ли класс к пользователям
                    string checkUsersQuery = @"
                        SELECT COUNT(*)
                        FROM Users5
                        WHERE ClassId = @Id";

                    SqlCommand checkUsersCommand =
                        new SqlCommand(checkUsersQuery, connection);

                    checkUsersCommand.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedClassId;

                    int usersCount = Convert.ToInt32(
                        checkUsersCommand.ExecuteScalar());

                    if (coursesCount > 0 || usersCount > 0)
                    {
                        MessageBox.Show(
                            "Нельзя удалить класс: к нему привязаны курсы или пользователи.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    string deleteQuery =
                        "DELETE FROM Classes WHERE Id = @Id";

                    SqlCommand deleteCommand =
                        new SqlCommand(deleteQuery, connection);

                    deleteCommand.Parameters.Add(
                        "@Id", SqlDbType.Int).Value = selectedClassId;

                    deleteCommand.ExecuteNonQuery();
                }

                MessageBox.Show("Класс успешно удалён.");

                ClearClassFields();
                LoadClasses();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления класса: " + ex.Message);
            }
        }

        private void ClassesDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                ClassesDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedClassId = Convert.ToInt32(row["Id"]);
            ClassNameTextBox.Text = row["Name"].ToString();
        }

        private void ClearClass_Click(object sender, RoutedEventArgs e)
        {
            ClearClassFields();
        }

        private void ClearClassFields()
        {
            selectedClassId = 0;
            ClassNameTextBox.Clear();
            ClassesDataGrid.SelectedItem = null;
        }

        private void RefreshClasses_Click(
            object sender, RoutedEventArgs e)
        {
            ClearClassFields();
            LoadClasses();
        }
    }
}
