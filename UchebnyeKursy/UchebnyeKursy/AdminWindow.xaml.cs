
using System.Windows;

namespace UchebnyeKursy
{
    public partial class AdminWindow : Window
    {
        private readonly int currentUserId;
        private readonly string currentUserName;

        public AdminWindow(int userId, string userName)
        {
            InitializeComponent();

            currentUserId = userId;
            currentUserName = userName;

            WelcomeText.Text =
                "Добро пожаловать, " + currentUserName;
        }

        private void Users_Click(object sender, RoutedEventArgs e)
        {
            UserManagementWindow window =
                new UserManagementWindow(currentUserId);

            window.ShowDialog();
        }

        private void Courses_Click(object sender, RoutedEventArgs e)
        {
            CoursesWindow window = new CoursesWindow();
            window.ShowDialog();
        }

        private void Subjects_Click(object sender, RoutedEventArgs e)
        {
            SubjectsWindow window = new SubjectsWindow();
            window.ShowDialog();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();
            window.Show();

            Close();
        }
    }
}
