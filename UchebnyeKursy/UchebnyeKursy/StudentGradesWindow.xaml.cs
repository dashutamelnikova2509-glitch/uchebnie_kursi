
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace UchebnyeKursy
{
    public partial class StudentGradesWindow : Window
    {
        private readonly int _studentId;
        private DataTable _gradesTable;
        private bool _isLoadingCourses = false;

        public StudentGradesWindow(int studentId)
        {
            InitializeComponent();

            _studentId = studentId;

            LoadCourses();
            LoadGrades(null);
        }

        // Загрузка курсов ученика
        private void LoadCourses()
        {
            try
            {
                _isLoadingCourses = true;

                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT DISTINCT
                            c.Id AS CourseId,
                            c.Name AS CourseName
                        FROM Enrollments e
                        INNER JOIN Courses c ON e.CourseId = c.Id
                        WHERE e.StudentId = @StudentId
                        ORDER BY c.Name";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = _studentId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(table);
                        }

                        CourseComboBox.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки курсов: " + ex.Message);
            }
            finally
            {
                _isLoadingCourses = false;
            }
        }

        // Загрузка оценок
        private void LoadGrades(int? courseId)
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    string query = @"
                        SELECT
                            c.Name AS CourseName,
                            s.Name AS SubjectName,
                            t.Name AS TaskName,
                            g.Value,
                            g.Points,
                            g.Comment,
                            g.GradedAt
                        FROM Answers a
                        INNER JOIN Grades g ON a.GradeId = g.Id
                        INNER JOIN Tasks t ON a.TaskId = t.Id
                        INNER JOIN Lessons l ON t.LessonId = l.Id
                        INNER JOIN Courses c ON l.CourseId = c.Id
                        INNER JOIN Subjects s ON c.SubjectId = s.Id
                        INNER JOIN Enrollments e
                            ON e.CourseId = c.Id
                           AND e.StudentId = a.StudentId
                        WHERE a.StudentId = @StudentId
                          AND g.TeacherId = c.TeacherId
                          AND (@CourseId IS NULL OR c.Id = @CourseId)
                        ORDER BY g.GradedAt DESC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = _studentId;

                        SqlParameter courseParameter =
                            command.Parameters.Add("@CourseId", SqlDbType.Int);

                        courseParameter.Value = courseId.HasValue
                            ? (object)courseId.Value
                            : DBNull.Value;

                        _gradesTable = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(_gradesTable);
                        }

                        GradesGrid.ItemsSource = _gradesTable.DefaultView;

                        SummaryTextBlock.Text =
                            "Проверенных работ: " + _gradesTable.Rows.Count;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки оценок: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор курса
        private void CourseComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (_isLoadingCourses)
                return;

            if (CourseComboBox.SelectedValue != null)
            {
                int courseId = Convert.ToInt32(
                    CourseComboBox.SelectedValue);

                LoadGrades(courseId);
            }
        }

        // Показать оценки по всем курсам
        private void ShowAllCourses_Click(object sender, RoutedEventArgs e)
        {
            CourseComboBox.SelectedIndex = -1;
            LoadGrades(null);
        }

        // Обновление
        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            int? courseId = null;

            if (CourseComboBox.SelectedValue != null)
            {
                courseId = Convert.ToInt32(
                    CourseComboBox.SelectedValue);
            }

            LoadCourses();
            LoadGrades(courseId);
        }
    }
}
