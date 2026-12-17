
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class StudentWindow : Window
    {
        private readonly int currentStudentId;
        private readonly string studentName;

        public StudentWindow(int studentId, string fullName)
        {
            InitializeComponent();

            currentStudentId = studentId;
            studentName = fullName;

            WelcomeText.Text = "Здравствуйте, " + studentName + "!";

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
                            c.Id AS CourseId,
                            c.Name AS CourseName,
                            s.Name AS SubjectName,
                            cl.Name AS ClassName,
                            u.FullName AS TeacherName
                        FROM Enrollments e
                        INNER JOIN Courses c ON e.CourseId = c.Id
                        INNER JOIN Subjects s ON c.SubjectId = s.Id
                        INNER JOIN Classes cl ON c.ClassId = cl.Id
                        INNER JOIN Users5 u ON c.TeacherId = u.Id
                        WHERE e.StudentId = @StudentId
                        ORDER BY c.Name";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = currentStudentId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(table);
                        }

                        CoursesGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить курсы:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CoursesGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // Откроем уроки выбранного курса на следующем этапе.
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

        private void OpenLessons_Click(object sender, RoutedEventArgs e)
        {
            if (CoursesGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите курс.");
                return;
            }

            DataRowView selectedCourse =
                CoursesGrid.SelectedItem as DataRowView;

            int courseId = Convert.ToInt32(selectedCourse["CourseId"]);
            string courseName = Convert.ToString(selectedCourse["CourseName"]);

            StudentLessonsWindow window =
                new StudentLessonsWindow(
                    currentStudentId,
                    courseId,
                    courseName);

            window.ShowDialog();
        }


        private void OpenGrades_Click(object sender, RoutedEventArgs e)
        {
            StudentGradesWindow window =
                new StudentGradesWindow(currentStudentId);

            window.ShowDialog();
        }

    }
}
