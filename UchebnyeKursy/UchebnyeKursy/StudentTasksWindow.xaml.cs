
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace UchebnyeKursy
{
    public partial class StudentTasksWindow : Window
    {
        private readonly int studentId;
        private readonly int courseId;
        private readonly int lessonId;
        private readonly string lessonName;

        public StudentTasksWindow(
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

            LessonNameText.Text = "Урок: " + lessonName;

            LoadTasks();
        }

        private void LoadTasks()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            t.Id,
                            t.Name,
                            t.Text,
                            t.DueDate,
                            CASE
                                WHEN a.Id IS NULL THEN N'Не выполнено'
                                WHEN a.GradeId IS NULL THEN N'На проверке'
                                ELSE N'Проверено'
                            END AS Status
                        FROM Tasks t
                        INNER JOIN Lessons l ON t.LessonId = l.Id
                        INNER JOIN Enrollments e ON e.CourseId = l.CourseId
                        LEFT JOIN Answers a
                            ON a.TaskId = t.Id
                            AND a.StudentId = e.StudentId
                        WHERE t.LessonId = @LessonId
                          AND l.CourseId = @CourseId
                          AND e.StudentId = @StudentId
                        ORDER BY t.DueDate";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@LessonId", SqlDbType.Int)
                            .Value = lessonId;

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

                        TasksGrid.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить задания:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenTask_Click(object sender, RoutedEventArgs e)
        {
            if (TasksGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите задание.");
                return;
            }

            DataRowView selectedTask =
                TasksGrid.SelectedItem as DataRowView;

            int taskId = Convert.ToInt32(selectedTask["Id"]);
            string taskName = Convert.ToString(selectedTask["Name"]);
            string taskText = Convert.ToString(selectedTask["Text"]);

            StudentAnswerWindow window =
                new StudentAnswerWindow(
                    studentId,
                    taskId,
                    taskName,
                    taskText);

            window.ShowDialog();

            LoadTasks();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadTasks();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
