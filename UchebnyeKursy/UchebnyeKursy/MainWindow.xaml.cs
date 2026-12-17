
using System;
using System.Data.SqlClient;
using System.Windows;

namespace UchebnyeKursy
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }

            try
            {
                int userId;
                string fullName;
                string storedPassword;
                string role;

                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT TOP 1
                            Id, FullName, [Password], Role
                        FROM Users5
                        WHERE Login = @Login
                          AND IsActive = 1";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Login", login);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                MessageBox.Show(
                                    "Неверный логин или пароль.",
                                    "Авторизация",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Warning);
                                return;
                            }

                            userId = reader.GetInt32(0);
                            fullName = Convert.ToString(reader["FullName"]);
                            storedPassword = Convert.ToString(reader["Password"]);
                            role = Convert.ToString(reader["Role"]);
                        }
                    }
                }

                if (!PasswordHasher.Verify(password, storedPassword))
                {
                    MessageBox.Show(
                        "Неверный логин или пароль.",
                        "Авторизация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Обновляем старый пароль до хешированного формата.

                if (!storedPassword.StartsWith("PBKDF2$"))
                {
                    using (SqlConnection connection = Database.GetConnection())
                    {
                        connection.Open();

                        string updateQuery = @"
                            UPDATE Users5
                            SET [Password] = @Password
                            WHERE Id = @Id
                              AND IsActive = 1";

                        using (SqlCommand command =
                               new SqlCommand(updateQuery, connection))
                        {
                            command.Parameters.AddWithValue(
                                "@Password", PasswordHasher.Hash(password));

                            command.Parameters.AddWithValue("@Id", userId);

                            command.ExecuteNonQuery();
                        }
                    }
                }

                if (role == "Admin")
                {
                    AdminWindow window =
                        new AdminWindow(userId, fullName);

                    window.Show();
                    Close();
                }
                else if (role == "Teacher")
                {
                    TeacherWindow window =
                        new TeacherWindow(userId, fullName);

                    window.Show();
                    Close();
                }
                else if (role == "Student")
                {
                    StudentWindow window =
                        new StudentWindow(userId, fullName);

                    window.Show();
                    Close();
                }
                else
                {
                    MessageBox.Show(
                        "Неизвестная роль пользователя: " + role,
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка авторизации:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            RegisterWindow window = new RegisterWindow();
            window.ShowDialog();
        }

        private void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            string error;

            if (Database.TestConnection(out error))
            {
                MessageBox.Show(
                    "Подключение к базе user50_db успешно!",
                    "Проверка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(
                    "Не удалось подключиться:\n" + error,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
