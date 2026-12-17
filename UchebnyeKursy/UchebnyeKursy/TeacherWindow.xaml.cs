
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class TeacherWindow : Window
    {
        private readonly int currentTeacherId;
        private readonly string currentTeacherName;

        private int selectedCourseId = 0;

        public TeacherWindow(int teacherId, string teacherName)
        {
            InitializeComponent();

            currentTeacherId = teacherId;
            currentTeacherName = teacherName;

            WelcomeText.Text =
                "Добро пожаловать, " + currentTeacherName;

            LoadCourses();
        }

        private void LoadCourses()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            c.Id,
                            c.Name,
                            s.Name AS SubjectName,
                            cl.Name AS ClassName
                        FROM Courses c
                        INNER JOIN Subjects s ON c.SubjectId = s.Id
                        INNER JOIN Classes cl ON c.ClassId = cl.Id
                        WHERE c.TeacherId = @TeacherId
                        ORDER BY c.Name";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@TeacherId", SqlDbType.Int).Value =
                            currentTeacherId;

                        SqlDataAdapter adapter =
                            new SqlDataAdapter(command);

                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        CoursesDataGrid.ItemsSource = table.DefaultView;
                    }
                }

                selectedCourseId = 0;
                StudentsDataGrid.ItemsSource = null;
                StudentsTitle.Text = "УЧЕНИКИ НА ВЫБРАННОМ КУРСЕ";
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

        private void LoadStudents(int courseId)
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            u.Id,
                            u.FullName,
                            u.Login,
                            ISNULL(cl.Name, N'Не указан') AS ClassName
                        FROM Enrollments e
                        INNER JOIN Users5 u ON e.StudentId = u.Id
                        LEFT JOIN Classes cl ON u.ClassId = cl.Id
                        WHERE e.CourseId = @CourseId
                          AND u.Role = N'Student'
                          AND u.IsActive = 1
                        ORDER BY u.FullName";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add(
                            "@CourseId", SqlDbType.Int).Value = courseId;

                        SqlDataAdapter adapter =
                            new SqlDataAdapter(command);

                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        StudentsDataGrid.ItemsSource = table.DefaultView;

                        StudentsTitle.Text =
                            "УЧЕНИКИ НА ВЫБРАННОМ КУРСЕ: " +
                            table.Rows.Count;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки учеников: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CoursesDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            DataRowView row =
                CoursesDataGrid.SelectedItem as DataRowView;

            if (row == null)
                return;

            selectedCourseId = Convert.ToInt32(row["Id"]);

            LoadStudents(selectedCourseId);
        }

        private void Lessons_Click(object sender, RoutedEventArgs e)
        {
            if (selectedCourseId == 0)
            {
                MessageBox.Show(
                    "Сначала выберите курс.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            DataRowView row =
                CoursesDataGrid.SelectedItem as DataRowView;

            string courseName = row == null
                ? ""
                : row["Name"].ToString();

            LessonsWindow window = new LessonsWindow(
                currentTeacherId,
                selectedCourseId,
                courseName);

            window.ShowDialog();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadCourses();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow window = new MainWindow();
            window.Show();
            Close();
        }

        private void OpenAnswers_Click(object sender, RoutedEventArgs e)
        {
            TeacherAnswersWindow window =
                new TeacherAnswersWindow(currentTeacherId);

            window.ShowDialog();
        }
    }
}
