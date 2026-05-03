using System;
using System.Collections.Generic;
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
        private const int BROADCAST_PORT = 45678;  // UDP 广播端口
        private const int TCP_PORT = 45679;         // TCP 命令端口

        public FormTeacher()
        {
            InitializeComponent();
        }

        private void FormTeacher_Load(object sender, EventArgs e)
        {
            cts = new CancellationTokenSource();
            // 启动 UDP 监听，接收学生端的广播
            _ = Task.Run(() => StartUdpListener(cts.Token), cts.Token);
            UpdateStatus("教师端已启动，正在监听学生...");
        }

        /// <summary>
        /// 启动 UDP 监听，接收学生端的广播消息
        /// </summary>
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

                        // 解析消息格式: STUDENT|IP|机器名
                        if (message.StartsWith("STUDENT|"))
                        {
                            string[] parts = message.Split('|');
                            if (parts.Length >= 3)
                            {
                                string ip = parts[1];
                                string machineName = parts[2];

                                // 更新学生列表
                                AddOrUpdateStudent(ip, machineName);
                            }
                        }
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"UDP 监听出错: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 添加或更新学生信息
        /// </summary>
        private void AddOrUpdateStudent(string ip, string machineName)
        {
            // 需要在 UI 线程上更新 ListBox
            this.Invoke(new Action(() =>
            {
                if (!students.ContainsKey(ip))
                {
                    var student = new StudentInfo
                    {
                        IP = ip,
                        MachineName = machineName,
                        LastSeen = DateTime.Now
                    };
                    students[ip] = student;
                    listBoxStudents.Items.Add($"{machineName} ({ip})");

                    UpdateStatus($"发现新学生: {machineName} ({ip})");
                }
                else
                {
                    // 更新最后在线时间
                    students[ip].LastSeen = DateTime.Now;
                }

                // 更新按钮状态
                btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
            }));
        }

        /// <summary>
        /// 刷新学生列表（移除超时的学生）
        /// </summary>
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            List<string> toRemove = new List<string>();

            foreach (var item in students)
            {
                // 如果超过 10 秒未收到广播，认为离线
                if ((DateTime.Now - item.Value.LastSeen).TotalSeconds > 10)
                {
                    toRemove.Add(item.Key);
                }
            }

            foreach (var ip in toRemove)
            {
                students.Remove(ip);
                // 从 ListBox 中移除
                for (int i = 0; i < listBoxStudents.Items.Count; i++)
                {
                    string item = listBoxStudents.Items[i].ToString();
                    if (item.Contains(ip))
                    {
                        listBoxStudents.Items.RemoveAt(i);
                        break;
                    }
                }
            }

            UpdateStatus($"刷新完成，当前在线学生: {students.Count}");
            btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
        }

        /// <summary>
        /// 选中学生时更新按钮状态
        /// </summary>
        private void listBoxStudents_SelectedIndexChanged(object sender, EventArgs e)
        {
            btnSendMessage.Enabled = listBoxStudents.SelectedItem != null;
        }

        /// <summary>
        /// 发送消息通知
        /// </summary>
        private async void btnSendMessage_Click(object sender, EventArgs e)
        {
            if (listBoxStudents.SelectedItem == null)
            {
                MessageBox.Show("请先选择一个学生", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string message = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(message))
            {
                MessageBox.Show("请输入要发送的消息", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 获取选中的学生 IP
            string selectedItem = listBoxStudents.SelectedItem.ToString();
            string ip = ExtractIPFromItem(selectedItem);

            if (!students.ContainsKey(ip))
            {
                MessageBox.Show("学生已离线", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnRefresh_Click(null, null);
                return;
            }

            btnSendMessage.Enabled = false;
            btnSendMessage.Text = "发送中...";

            // 发送命令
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
                MessageBox.Show($"发送失败，请检查学生机 {students[ip].MachineName} 是否在线", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 从 ListBox 项中提取 IP 地址
        /// </summary>
        private string ExtractIPFromItem(string item)
        {
            // 格式: 机器名 (IP)
            int start = item.LastIndexOf('(');
            int end = item.LastIndexOf(')');
            if (start >= 0 && end > start)
            {
                return item.Substring(start + 1, end - start - 1);
            }
            return "";
        }

        /// <summary>
        /// 向指定学生发送 TCP 命令
        /// </summary>
        private async Task<bool> SendCommand(string ip, string command)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    // 尝试连接，超时时间 3 秒
                    var connectTask = client.ConnectAsync(ip, TCP_PORT);
                    if (await Task.WhenAny(connectTask, Task.Delay(3000)) != connectTask)
                    {
                        return false; // 连接超时
                    }

                    using (var stream = client.GetStream())
                    {
                        byte[] data = Encoding.UTF8.GetBytes(command);
                        await stream.WriteAsync(data, 0, data.Length);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送命令失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 更新状态栏
        /// </summary>
        private void UpdateStatus(string message)
        {
            this.Invoke(new Action(() =>
            {
                lblStatus.Text = message;
            }));
        }

        /// <summary>
        /// 窗体关闭时的清理
        /// </summary>
        private void FormTeacher_FormClosing(object sender, FormClosingEventArgs e)
        {
            cts?.Cancel();
            udpListener?.Close();
        }

        /// <summary>
        /// 学生信息类
        /// </summary>
        private class StudentInfo
        {
            public string IP { get; set; }
            public string MachineName { get; set; }
            public DateTime LastSeen { get; set; }
        }
    }
}