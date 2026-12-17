
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace UchebnyeKursy
{
    public partial class StudentLessonWindow : Window
    {
        private readonly int studentId;
        private readonly int courseId;
        private readonly int lessonId;
        private readonly string lessonName;

        public StudentLessonWindow(
            int studentId,
            int courseId,
            int lessonId,
            string lessonName)
        {
            InitializeComponent();

            this.studentId = studentId;
            this.courseId = courseId;
            this.lessonId = lessonId;
            this.lessonName = lessonName;

            LessonNameText.Text = lessonName;

            LoadLessonContent();
        }

        private void LoadLessonContent()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT l.Name, l.Content
                        FROM Lessons l
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        INNER JOIN Enrollments e ON e.CourseId = c.Id
                        WHERE l.Id = @LessonId
                          AND l.CourseId = @CourseId
                          AND e.StudentId = @StudentId";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@LessonId", SqlDbType.Int)
                            .Value = lessonId;

                        command.Parameters.Add("@CourseId", SqlDbType.Int)
                            .Value = courseId;

                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = studentId;

                        using (SqlDataAdapter adapter =
                               new SqlDataAdapter(command))
                        {
                            DataTable table = new DataTable();
                            adapter.Fill(table);

                            if (table.Rows.Count > 0)
                            {
                                LessonContentText.Text =
                                    Convert.ToString(table.Rows[0]["Content"]);

                                LessonNameText.Text =
                                    Convert.ToString(table.Rows[0]["Name"]);
                            }
                            else
                            {
                                LessonContentText.Text =
                                    "Содержание урока не найдено.";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки урока:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenTasks_Click(object sender, RoutedEventArgs e)
        {
            StudentTasksWindow window =
                new StudentTasksWindow(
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
