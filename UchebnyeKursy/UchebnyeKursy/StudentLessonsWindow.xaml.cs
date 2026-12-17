using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace UchebnyeKursy
{
    public partial class StudentLessonsWindow : Window
    {
        private readonly int courseId;
        private readonly string courseName;
        private readonly int studentId;

        public StudentLessonsWindow(
            int studentId,
            int courseId,
            string courseName)
        {
            InitializeComponent();

            this.studentId = studentId;
            this.courseId = courseId;
            this.courseName = courseName;

            CourseNameText.Text = "Курс: " + courseName;

            LoadLessons();
        }

        private void LoadLessons()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT l.Id, l.Name
                        FROM Lessons l
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        INNER JOIN Enrollments e ON e.CourseId = c.Id
                        WHERE l.CourseId = @CourseId
                          AND e.StudentId = @StudentId
                        ORDER BY l.Id";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@CourseId", SqlDbType.Int)
                            .Value = courseId;

                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = studentId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter =
                               new SqlDataAdapter(command))
                        {
                            adapter.Fill(table);
                        }

                        LessonsGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить уроки:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenLesson_Click(object sender, RoutedEventArgs e)
        {
            if (LessonsGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите урок.");
                return;
            }

            DataRowView selectedLesson =
                LessonsGrid.SelectedItem as DataRowView;

            int lessonId = Convert.ToInt32(selectedLesson["Id"]);
            string lessonName = Convert.ToString(selectedLesson["Name"]);

            StudentLessonWindow window =
                new StudentLessonWindow(
                    studentId,
                    courseId,
                    lessonId,
                    lessonName);

            window.ShowDialog();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
