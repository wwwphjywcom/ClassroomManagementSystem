using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TeacherClient
{
    public partial class FormTeacher : Form
    {
        private UdpClient udpListener;
        private CancellationTokenSource cts;
        private Dictionary<string, StudentInfo> students = new Dictionary<string, StudentInfo>();
        private const int BROADCAST_PORT = 45678;
        private const int TCP_PORT = 45679;

        public FormTeacher()
        {
            InitializeComponent();
        }

        private void FormTeacher_Load(object sender, EventArgs e)
        {
            cts = new CancellationTokenSource();
            _ = Task.Run(() => StartUdpListener(cts.Token), cts.Token);
            UpdateStatus("教师端已启动，正在监听学生...");
        }

        private async Task StartUdpListener(CancellationToken token)
        {
            using (udpListener = new UdpClient(BROADCAST_PORT))
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        var result = await udpListener.ReceiveAsync();
                        string message = Encoding.UTF8.GetString(result.Buffer);

                        if (message.StartsWith("STUDENT|"))
                        {
                            string[] parts = message.Split('|');
                            if (parts.Length >= 3)
                            {
                                string ip = parts[1];
                                string machineName = parts[2];
                                int screenW = 1920;
                                int screenH = 1080;
                                if (parts.Length >= 5)
                                {
                                    int.TryParse(parts[3], out screenW);
                                    int.TryParse(parts[4], out screenH);
                                }
                                AddOrUpdateStudent(ip, machineName, screenW, screenH);
                            }
                        }
                    }
                    catch (TaskCanceledException) { break; }
                    catch (Exception ex) { Console.WriteLine($"UDP 监听出错: {ex.Message}"); }
                }
            }
        }

        private void AddOrUpdateStudent(string ip, string machineName, int screenWidth = 1920, int screenHeight = 1080)
        {
            this.Invoke(new Action(() =>
            {
                if (!students.ContainsKey(ip))
                {
                    var student = new StudentInfo
                    {
                        IP = ip,
                        MachineName = machineName,
                        LastSeen = DateTime.Now,
                        ScreenWidth = screenWidth,
                        ScreenHeight = screenHeight
                    };
                    students[ip] = student;
                    listBoxStudents.Items.Add($"{machineName} ({ip})");
                    UpdateStatus($"发现新学生: {machineName} ({ip})");
                }
                else
                {
                    students[ip].LastSeen = DateTime.Now;
                }

                btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
                btnScreenshot.Enabled = listBoxStudents.SelectedItem != null;
                btnRemoteControl.Enabled = listBoxStudents.SelectedItem != null;
            }));
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            List<string> toRemove = new List<string>();
            foreach (var item in students)
            {
                if ((DateTime.Now - item.Value.LastSeen).TotalSeconds > 10)
                    toRemove.Add(item.Key);
            }

            foreach (var ip in toRemove)
            {
                students.Remove(ip);
                for (int i = 0; i < listBoxStudents.Items.Count; i++)
                {
                    if (listBoxStudents.Items[i].ToString().Contains(ip))
                    {
                        listBoxStudents.Items.RemoveAt(i);
                        break;
                    }
                }
            }

            UpdateStatus($"刷新完成，当前在线学生: {students.Count}");
            btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
            btnScreenshot.Enabled = listBoxStudents.SelectedItem != null;
            btnRemoteControl.Enabled = listBoxStudents.SelectedItem != null;
        }

        private void listBoxStudents_SelectedIndexChanged(object sender, EventArgs e)
        {
            btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
            btnScreenshot.Enabled = listBoxStudents.SelectedItem != null;
            btnRemoteControl.Enabled = listBoxStudents.SelectedItem != null;
        }

        private async void btnSendMessage_Click(object sender, EventArgs e)
        {
            if (listBoxStudents.SelectedItem == null)
            {
                MessageBox.Show("请先选择一个学生", "提示");
                return;
            }

            string message = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(message))
            {
                MessageBox.Show("请输入要发送的消息", "提示");
                return;
            }

            string selectedItem = listBoxStudents.SelectedItem.ToString();
            string ip = ExtractIPFromItem(selectedItem);

            if (!students.ContainsKey(ip))
            {
                MessageBox.Show("学生已离线", "错误");
                return;
            }

            btnSendMessage.Enabled = false;
            btnSendMessage.Text = "发送中...";
            bool success = await SendCommand(ip, $"SHOWMESSAGE|{message}");
            btnSendMessage.Text = "发送消息";
            btnSendMessage.Enabled = true;

            if (success)
            {
                UpdateStatus($"消息已发送到 {students[ip].MachineName}");
                txtMessage.Clear();
            }
            else
            {
                MessageBox.Show("发送失败", "错误");
            }
        }

        private async void btnScreenshot_Click(object sender, EventArgs e)
        {
            if (listBoxStudents.SelectedItem == null)
            {
                MessageBox.Show("请先选择一个学生", "提示");
                return;
            }

            string selectedItem = listBoxStudents.SelectedItem.ToString();
            string ip = ExtractIPFromItem(selectedItem);

            if (!students.ContainsKey(ip))
            {
                MessageBox.Show("学生已离线", "错误");
                return;
            }

            btnScreenshot.Enabled = false;
            btnScreenshot.Text = "请求中...";
            bool success = await SendScreenshotCommand(ip);
            btnScreenshot.Text = "请求截图";
            btnScreenshot.Enabled = true;

            if (!success)
            {
                MessageBox.Show("截图请求失败", "错误");
            }
        }

        private async void btnRemoteControl_Click(object sender, EventArgs e)
        {
            if (listBoxStudents.SelectedItem == null)
            {
                MessageBox.Show("请先选择一个学生", "提示");
                return;
            }

            string selectedItem = listBoxStudents.SelectedItem.ToString();
            string ip = ExtractIPFromItem(selectedItem);

            if (!students.ContainsKey(ip))
            {
                MessageBox.Show("学生已离线", "错误");
                return;
            }

            StudentInfo student = students[ip];

            RemoteControlForm remoteForm = new RemoteControlForm(ip, TCP_PORT, student.ScreenWidth, student.ScreenHeight);
            remoteForm.ShowDialog();
        }

        private async Task<bool> SendScreenshotCommand(string ip)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var connectTask = client.ConnectAsync(ip, TCP_PORT);
                    if (await Task.WhenAny(connectTask, Task.Delay(3000)) != connectTask)
                        return false;

                    using (var stream = client.GetStream())
                    {
                        byte[] commandData = Encoding.UTF8.GetBytes("SCREENSHOT");
                        await stream.WriteAsync(commandData, 0, commandData.Length);

                        byte[] headerBuffer = new byte[4096];
                        int bytesRead = await stream.ReadAsync(headerBuffer, 0, headerBuffer.Length);
                        string header = Encoding.UTF8.GetString(headerBuffer, 0, bytesRead);

                        if (header.StartsWith("SCREENSHOT_RESPONSE|"))
                        {
                            string[] parts = header.Split('|');
                            if (parts.Length >= 3 && int.TryParse(parts[1], out int dataLength))
                            {
                                byte[] imageData = new byte[dataLength];
                                int totalRead = 0;
                                while (totalRead < dataLength)
                                {
                                    int read = await stream.ReadAsync(imageData, totalRead, dataLength - totalRead);
                                    totalRead += read;
                                }
                                DisplayImage(imageData);
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine($"截图失败: {ex.Message}"); }
            return false;
        }

        private async Task<bool> SendCommand(string ip, string command)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var connectTask = client.ConnectAsync(ip, TCP_PORT);
                    if (await Task.WhenAny(connectTask, Task.Delay(3000)) != connectTask)
                        return false;

                    using (var stream = client.GetStream())
                    {
                        byte[] data = Encoding.UTF8.GetBytes(command);
                        await stream.WriteAsync(data, 0, data.Length);
                        return true;
                    }
                }
            }
            catch { return false; }
        }

        private void DisplayImage(byte[] imageData)
        {
            this.Invoke(new Action(() =>
            {
                using (MemoryStream ms = new MemoryStream(imageData))
                {
                    Image img = Image.FromStream(ms);
                    if (picStudentScreen.Image != null)
                        picStudentScreen.Image.Dispose();
                    picStudentScreen.Image = img;
                    UpdateStatus($"已接收截图，大小: {imageData.Length / 1024} KB");
                }
            }));
        }

        private string ExtractIPFromItem(string item)
        {
            int start = item.LastIndexOf('(');
            int end = item.LastIndexOf(')');
            if (start >= 0 && end > start)
                return item.Substring(start + 1, end - start - 1);
            return "";
        }

        private void UpdateStatus(string message)
        {
            this.Invoke(new Action(() => { lblStatus.Text = message; }));
        }

        private void FormTeacher_FormClosing(object sender, FormClosingEventArgs e)
        {
            cts?.Cancel();
            udpListener?.Close();
        }

        private class StudentInfo
        {
            public string IP { get; set; }
            public string MachineName { get; set; }
            public DateTime LastSeen { get; set; }
            public int ScreenWidth { get; set; } = 1920;
            public int ScreenHeight { get; set; } = 1080;
        }
    }
}