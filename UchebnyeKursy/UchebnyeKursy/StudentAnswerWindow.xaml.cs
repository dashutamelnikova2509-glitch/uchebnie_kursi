
using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace UchebnyeKursy
{
    public partial class StudentAnswerWindow : Window
    {
        private readonly int studentId;
        private readonly int taskId;

        private readonly ObservableCollection<AttachedFile> attachedFiles =
            new ObservableCollection<AttachedFile>();

        private const int MaxFileSize = 10 * 1024 * 1024;
        private const int MaxTotalSize = 25 * 1024 * 1024;
        private const int MaxFileCount = 5;

        private static readonly string[] AllowedExtensions =
        {
            ".pdf", ".doc", ".docx",
            ".xls", ".xlsx",
            ".ppt", ".pptx",
            ".jpg", ".jpeg", ".png",
            ".txt", ".zip"
        };

        public StudentAnswerWindow(
            int studentId,
            int taskId,
            string taskName,
            string taskText)
        {
            InitializeComponent();

            this.studentId = studentId;
            this.taskId = taskId;

            TaskNameText.Text = taskName;
            TaskDescriptionText.Text = taskText;

            FilesGrid.ItemsSource = attachedFiles;

            LoadPreviousAnswer();
        }

        private void LoadPreviousAnswer()
        {
            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT TOP 1 Text
                        FROM Answers
                        WHERE TaskId = @TaskId
                          AND StudentId = @StudentId
                        ORDER BY SubmittedAt DESC, Id DESC";

                    using (SqlCommand command =
                           new SqlCommand(query, connection))
                    {
                        command.Parameters.Add("@TaskId", SqlDbType.Int)
                            .Value = taskId;

                        command.Parameters.Add("@StudentId", SqlDbType.Int)
                            .Value = studentId;

                        object result = command.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            AnswerBox.Text = Convert.ToString(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить предыдущий ответ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите файлы",
                Multiselect = true,
                Filter =
                    "Поддерживаемые файлы|" +
                    "*.pdf;*.doc;*.docx;*.xls;*.xlsx;" +
                    "*.ppt;*.pptx;*.jpg;*.jpeg;*.png;*.txt;*.zip|" +
                    "Все файлы|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            foreach (string filePath in dialog.FileNames)
            {
                try
                {
                    if (attachedFiles.Count >= MaxFileCount)
                    {
                        MessageBox.Show(
                            "Можно прикрепить не более 5 файлов.");
                        break;
                    }

                    string extension =
                        Path.GetExtension(filePath).ToLowerInvariant();

                    if (!AllowedExtensions.Contains(extension))
                    {
                        MessageBox.Show(
                            "Формат файла не поддерживается: " +
                            Path.GetFileName(filePath));
                        continue;
                    }

                    if (attachedFiles.Any(
                        f => string.Equals(
                            f.FileName,
                            Path.GetFileName(filePath),
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    FileInfo info = new FileInfo(filePath);

                    if (info.Length > MaxFileSize)
                    {
                        MessageBox.Show(
                            "Размер одного файла не должен превышать 10 МБ:\n" +
                            info.Name);
                        continue;
                    }

                    long currentSize = attachedFiles.Sum(f => (long)f.Data.Length);

                    if (currentSize + info.Length > MaxTotalSize)
                    {
                        MessageBox.Show(
                            "Общий размер файлов не должен превышать 25 МБ.");
                        break;
                    }

                    AttachedFile attachedFile = new AttachedFile
                    {
                        FileName = info.Name,
                        Data = File.ReadAllBytes(filePath),
                        ContentType = GetContentType(extension)
                    };

                    attachedFiles.Add(attachedFile);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Не удалось добавить файл:\n" + ex.Message);
                }
            }
        }

        private string GetContentType(string extension)
        {
            switch (extension)
            {
                case ".pdf": return "application/pdf";
                case ".doc": return "application/msword";
                case ".docx":
                    return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                case ".xls": return "application/vnd.ms-excel";
                case ".xlsx":
                    return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                case ".ppt": return "application/vnd.ms-powerpoint";
                case ".pptx":
                    return "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".png": return "image/png";
                case ".txt": return "text/plain";
                case ".zip": return "application/zip";
                default: return "application/octet-stream";
            }
        }

        private void RemoveFile_Click(object sender, RoutedEventArgs e)
        {
            AttachedFile selectedFile =
                FilesGrid.SelectedItem as AttachedFile;

            if (selectedFile == null)
            {
                MessageBox.Show("Выберите файл для удаления.");
                return;
            }

            attachedFiles.Remove(selectedFile);
        }

        private void SubmitAnswer_Click(object sender, RoutedEventArgs e)
        {
            string answer = AnswerBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(answer) &&
                attachedFiles.Count == 0)
            {
                MessageBox.Show(
                    "Напишите ответ или прикрепите хотя бы один файл.");
                return;
            }

            try
            {
                using (SqlConnection connection = Database.GetConnection())
                {
                    connection.Open();

                    using (SqlTransaction transaction =
                           connection.BeginTransaction())
                    {
                        try
                        {
                            int answerId = GetOrCreateAnswer(
                                connection,
                                transaction,
                                answer);

                            if (answerId == -1)
                            {
                                transaction.Rollback();
                                return;
                            }

                            string deleteQuery = @"
                                DELETE FROM AnswerFiles
                                WHERE AnswerId = @AnswerId";

                            using (SqlCommand deleteCommand =
                                   new SqlCommand(
                                       deleteQuery,
                                       connection,
                                       transaction))
                            {
                                deleteCommand.Parameters.Add(
                                    "@AnswerId", SqlDbType.Int).Value = answerId;

                                deleteCommand.ExecuteNonQuery();
                            }

                            foreach (AttachedFile file in attachedFiles)
                            {
                                string insertFileQuery = @"
                                    INSERT INTO AnswerFiles
                                    (AnswerId, FileName, FileData, ContentType)
                                    VALUES
                                    (@AnswerId, @FileName, @FileData, @ContentType)";

                                using (SqlCommand fileCommand =
                                       new SqlCommand(
                                           insertFileQuery,
                                           connection,
                                           transaction))
                                {
                                    fileCommand.Parameters.Add(
                                        "@AnswerId", SqlDbType.Int).Value = answerId;

                                    fileCommand.Parameters.Add(
                                        "@FileName", SqlDbType.NVarChar, 255)
                                        .Value = file.FileName;

                                    fileCommand.Parameters.Add(
                                        "@FileData", SqlDbType.VarBinary, -1)
                                        .Value = file.Data;

                                    fileCommand.Parameters.Add(
                                        "@ContentType", SqlDbType.NVarChar, 150)
                                        .Value = file.ContentType;

                                    fileCommand.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }

                MessageBox.Show(
                    "Ответ и файлы успешно отправлены преподавателю!",
                    "Отправка ответа",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось отправить ответ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private int GetOrCreateAnswer(
            SqlConnection connection,
            SqlTransaction transaction,
            string answer)
        {
            string checkQuery = @"
                SELECT TOP 1 Id, GradeId
                FROM Answers
                WHERE TaskId = @TaskId
                  AND StudentId = @StudentId
                ORDER BY SubmittedAt DESC, Id DESC";

            object existingId = null;
            object gradeId = null;

            using (SqlCommand command =
                   new SqlCommand(checkQuery, connection, transaction))
            {
                command.Parameters.Add("@TaskId", SqlDbType.Int).Value = taskId;
                command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        existingId = reader["Id"];
                        gradeId = reader["GradeId"];
                    }
                }
            }

            if (existingId != null)
            {
                if (gradeId != DBNull.Value)
                {
                    MessageBox.Show(
                        "Это задание уже проверено. Изменить ответ нельзя.",
                        "Ответ проверен",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    return -1;
                }

                int id = Convert.ToInt32(existingId);

                string updateQuery = @"
                    UPDATE Answers
                    SET Text = @Text,
                        SubmittedAt = SYSDATETIME()
                    WHERE Id = @Id
                      AND StudentId = @StudentId";

                using (SqlCommand command =
                       new SqlCommand(updateQuery, connection, transaction))
                {
                    command.Parameters.Add("@Text", SqlDbType.NVarChar, -1)
                        .Value = answer;

                    command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    command.Parameters.Add("@StudentId", SqlDbType.Int)
                        .Value = studentId;

                    command.ExecuteNonQuery();
                }

                return id;
            }

            string insertQuery = @"
                INSERT INTO Answers
                    (TaskId, StudentId, Text, SubmittedAt, GradeId)
                VALUES
                    (@TaskId, @StudentId, @Text, SYSDATETIME(), NULL);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlCommand command =
                   new SqlCommand(insertQuery, connection, transaction))
            {
                command.Parameters.Add("@TaskId", SqlDbType.Int).Value = taskId;
                command.Parameters.Add("@StudentId", SqlDbType.Int).Value = studentId;

                command.Parameters.Add("@Text", SqlDbType.NVarChar, -1)
                    .Value = answer;

                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    public class AttachedFile
    {
        public string FileName { get; set; }
        public byte[] Data { get; set; }
        public string ContentType { get; set; }

        public string FileSize
        {
            get
            {
                return (Data.Length / 1024.0).ToString("0.0") + " КБ";
            }
        }
    }
}
