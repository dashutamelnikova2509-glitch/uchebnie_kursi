
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class UserManagementWindow : Window
    {
        private readonly int currentAdminId;
        private int selectedUserId = -1;
        private bool selectedUserActive = true;

        public UserManagementWindow(int adminId)
        {
            InitializeComponent();

            currentAdminId = adminId;

            LoadUsers();
        }

        // Загрузка пользователей

        private void LoadUsers()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT
                            Id,
                            FullName,
                            Login,
                            Role,
                            ClassId,
                            IsActive
                        FROM Users5
                        WHERE (@ShowInactive = 1 OR IsActive = 1)
                        ORDER BY IsActive DESC, Id";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@ShowInactive",
                            SqlDbType.Bit).Value =
                            ShowInactiveCheck.IsChecked == true;

                        using (SqlDataAdapter adapter =
                               new SqlDataAdapter(command))
                        {
                            DataTable table = new DataTable();

                            adapter.Fill(table);

                            UsersGrid.ItemsSource = table.DefaultView;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки пользователей:\n" + ex.Message);
            }
        }

        // Выбор пользователя в таблице

        private void UsersGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                UsersGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedUserId = Convert.ToInt32(row["Id"]);

            FullNameBox.Text =
                Convert.ToString(row["FullName"]);

            LoginBox.Text =
                Convert.ToString(row["Login"]);

            selectedUserActive =
                Convert.ToBoolean(row["IsActive"]);

            string role = Convert.ToString(row["Role"]);

            RoleBox.SelectedIndex = -1;

            foreach (ComboBoxItem item in RoleBox.Items)
            {
                if (Convert.ToString(item.Content) == role)
                {
                    RoleBox.SelectedItem = item;
                    break;
                }
            }

            PasswordBox.Clear();
        }

        // Получение выбранной роли

        private string GetRole()
        {
            ComboBoxItem item =
                RoleBox.SelectedItem as ComboBoxItem;

            if (item == null)
                return "";

            return Convert.ToString(item.Content);
        }

        // Проверка введённых данных

        private bool ValidateInput(bool passwordRequired)
        {
            string fullName = FullNameBox.Text.Trim();
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                MessageBox.Show("Введите ФИО.");
                return false;
            }

            if (fullName.Length > 50)
            {
                MessageBox.Show(
                    "ФИО не должно превышать 50 символов.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин.");
                return false;
            }

            if (login.Length > 50)
            {
                MessageBox.Show(
                    "Логин не должен превышать 50 символов.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(GetRole()))
            {
                MessageBox.Show("Выберите роль.");
                return false;
            }

            if (passwordRequired && password.Length < 6)
            {
                MessageBox.Show(
                    "Пароль должен содержать минимум 6 символов.");
                return false;
            }

            if (password.Length > 70)
            {
                MessageBox.Show("Пароль слишком длинный.");
                return false;
            }

            if (!passwordRequired &&
                password.Length > 0 &&
                password.Length < 6)
            {
                MessageBox.Show(
                    "Новый пароль должен содержать минимум 6 символов.");
                return false;
            }

            return true;
        }

        // Проверка уникальности логина

        private bool LoginExists(
            SqlConnection connection,
            string login,
            int excludeId = -1)
        {
            string query = @"
                SELECT COUNT(*)
                FROM Users5
                WHERE Login = @Login
                  AND Id <> @Id";

            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@Login", login);
                command.Parameters.AddWithValue("@Id", excludeId);

                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        // Добавление пользователя

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput(true))
                return;

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string login = LoginBox.Text.Trim();

                    if (LoginExists(connection, login))
                    {
                        MessageBox.Show(
                            "Пользователь с таким логином уже существует.");
                        return;
                    }

                    string query = @"
                        INSERT INTO Users5
                        (
                            FullName,
                            Login,
                            Password,
                            Role,
                            ClassId,
                            IsActive
                        )
                        VALUES
                        (
                            @FullName,
                            @Login,
                            @Password,
                            @Role,
                            NULL,
                            1
                        )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@FullName",
                            FullNameBox.Text.Trim());

                        command.Parameters.AddWithValue(
                            "@Login",
                            login);

                        command.Parameters.AddWithValue(
                            "@Password",
                            PasswordHasher.Hash(PasswordBox.Password));

                        command.Parameters.AddWithValue(
                            "@Role",
                            GetRole());

                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    "Пользователь успешно добавлен!");

                ClearFields();
                LoadUsers();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка добавления пользователя:\n" + ex.Message);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка:\n" + ex.Message);
            }
        }

        // Редактирование пользователя

        private void Update_Click(object sender, RoutedEventArgs e)
        {
            if (selectedUserId == -1)
            {
                MessageBox.Show(
                    "Сначала выберите пользователя в таблице.");
                return;
            }

            if (!ValidateInput(false))
                return;

            string newRole = GetRole();

            if (selectedUserId == currentAdminId &&
                newRole != "Admin")
            {
                MessageBox.Show(
                    "Нельзя изменить собственную роль администратора.");
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string login = LoginBox.Text.Trim();

                    if (LoginExists(connection, login, selectedUserId))
                    {
                        MessageBox.Show(
                            "Этот логин уже занят другим пользователем.");
                        return;
                    }

                    string query;

                    if (!string.IsNullOrEmpty(PasswordBox.Password))
                    {
                        query = @"
                            UPDATE Users5
                            SET
                                FullName = @FullName,
                                Login = @Login,
                                Password = @Password,
                                Role = @Role
                            WHERE Id = @Id";
                    }
                    else
                    {
                        query = @"
                            UPDATE Users5
                            SET
                                FullName = @FullName,
                                Login = @Login,
                                Role = @Role
                            WHERE Id = @Id";
                    }

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@FullName",
                            FullNameBox.Text.Trim());

                        command.Parameters.AddWithValue(
                            "@Login", login);

                        command.Parameters.AddWithValue(
                            "@Role", newRole);

                        command.Parameters.AddWithValue(
                            "@Id", selectedUserId);

                        if (!string.IsNullOrEmpty(PasswordBox.Password))
                        {
                            command.Parameters.AddWithValue(
                                "@Password",
                                PasswordHasher.Hash(PasswordBox.Password));
                        }

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Пользователь не найден.");
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Данные пользователя успешно изменены!");

                ClearFields();
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка изменения пользователя:\n" + ex.Message);
            }
        }

        // Мягкое удаление (деактивация)

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedUserId == -1)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }

            if (selectedUserId == currentAdminId)
            {
                MessageBox.Show(
                    "Нельзя деактивировать собственную учётную запись.");
                return;
            }

            if (!selectedUserActive)
            {
                MessageBox.Show("Этот пользователь уже неактивен.");
                return;
            }

            if (MessageBox.Show(
                "Деактивировать пользователя?\n\n" +
                "Его оценки, ответы и история обучения сохранятся.",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        UPDATE Users5
                        SET IsActive = 0
                        WHERE Id = @Id
                          AND IsActive = 1
                          AND
                          (
                              Role <> 'Admin'
                              OR
                              (
                                  SELECT COUNT(*)
                                  FROM Users5
                                  WHERE Role = 'Admin'
                                    AND IsActive = 1
                              ) > 1
                          )";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@Id", selectedUserId);

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Не удалось деактивировать пользователя.\n" +
                                "Возможно, он уже неактивен или является последним администратором.");
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Пользователь успешно деактивирован.");

                ClearFields();
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка деактивации:\n" + ex.Message);
            }
        }

        // Восстановление пользователя

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            if (selectedUserId == -1)
            {
                MessageBox.Show("Выберите пользователя.");
                return;
            }

            if (selectedUserActive)
            {
                MessageBox.Show("Этот пользователь уже активен.");
                return;
            }

            if (MessageBox.Show(
                "Восстановить учётную запись пользователя?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        UPDATE Users5
                        SET IsActive = 1
                        WHERE Id = @Id
                          AND IsActive = 0";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue(
                            "@Id", selectedUserId);

                        int result = command.ExecuteNonQuery();

                        if (result == 0)
                        {
                            MessageBox.Show(
                                "Пользователь не найден или уже активен.");
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Учётная запись успешно восстановлена!");

                ClearFields();
                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка восстановления:\n" + ex.Message);
            }
        }

        // Очистка полей

        private void ClearFields()
        {
            selectedUserId = -1;
            selectedUserActive = true;

            UsersGrid.SelectedItem = null;

            FullNameBox.Clear();
            LoginBox.Clear();
            PasswordBox.Clear();

            RoleBox.SelectedIndex = -1;
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
        }

        // Обновление списка

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            ClearFields();
            LoadUsers();
        }

        // Показ неактивных пользователей

        private void ShowInactiveCheck_Changed(
            object sender, RoutedEventArgs e)
        {
            if (!IsInitialized)
                return;

            ClearFields();
            LoadUsers();
        }
    }
}
