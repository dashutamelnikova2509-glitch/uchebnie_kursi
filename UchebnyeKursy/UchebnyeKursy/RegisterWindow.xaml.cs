
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;

namespace UchebnyeKursy
{
    public partial class RegisterWindow : Window
    {
        public class ClassItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public RegisterWindow()
        {
            InitializeComponent();
            LoadClasses();
        }

        private void LoadClasses()
        {
            try
            {
                List<ClassItem> classes = new List<ClassItem>();

                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query =
                        "SELECT Id, Name FROM Classes ORDER BY Name";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            classes.Add(new ClassItem
                            {
                                Id = reader.GetInt32(0),
                                Name = Convert.ToString(reader["Name"])
                            });
                        }
                    }
                }

                ClassCombo.ItemsSource = classes;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить классы:\n" + ex.Message);
            }
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            string fullName = FullNameBox.Text.Trim();
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;
            string confirm = ConfirmPasswordBox.Password;

            // В Users5 FullName имеет ограничение nvarchar(50).
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Заполните ФИО, логин и пароль.");
                return;
            }

            if (fullName.Length > 50)
            {
                MessageBox.Show("ФИО не должно превышать 50 символов.");
                return;
            }

            if (login.Length > 50)
            {
                MessageBox.Show("Логин не должен превышать 50 символов.");
                return;
            }

            if (password.Length < 6)
            {
                MessageBox.Show("Пароль должен содержать минимум 6 символов.");
                return;
            }

            if (password.Length > 70)
            {
                MessageBox.Show("Пароль слишком длинный.");
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show("Пароли не совпадают.");
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    // Проверяем уникальность логина.
                    string checkQuery = @"
                        SELECT COUNT(*)
                        FROM Users5
                        WHERE Login = @Login";

                    using (SqlCommand check =
                           new SqlCommand(checkQuery, connection))
                    {
                        check.Parameters.AddWithValue("@Login", login);

                        int count = Convert.ToInt32(check.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show("Такой логин уже существует.");
                            return;
                        }
                    }

                    string query = @"
                        INSERT INTO Users5
                        (FullName, Login, Password, Role, ClassId, IsActive)
                        VALUES
                        (@FullName, @Login, @Password, @Role, @ClassId, 1)";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@FullName", fullName);
                        command.Parameters.AddWithValue("@Login", login);

                        command.Parameters.AddWithValue(
                            "@Password", PasswordHasher.Hash(password));

                        command.Parameters.AddWithValue("@Role", "Student");

                        command.Parameters.AddWithValue(
                            "@ClassId",
                            ClassCombo.SelectedValue == null
                                ? (object)DBNull.Value
                                : ClassCombo.SelectedValue);

                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    "Регистрация успешно завершена!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка сохранения пользователя:\n" + ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка регистрации:\n" + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
