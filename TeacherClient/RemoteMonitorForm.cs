using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TeacherClient
{
    public partial class RemoteMonitorForm : Form
    {
        private string studentIP;
        private int tcpPort;
        private TcpClient tcpClient;
        private NetworkStream stream;
        private bool isRunning = true;
        private CancellationTokenSource cts;

        private int studentScreenWidth;
        private int studentScreenHeight;

        private Label lblStatus;
        private Button btnExit;

        public RemoteMonitorForm(string ip, int port, int screenWidth, int screenHeight)
        {
            studentIP = ip;
            tcpPort = port;
            studentScreenWidth = screenWidth;
            studentScreenHeight = screenHeight;
            InitializeComponent();
            this.FormClosing += RemoteMonitorForm_FormClosing;
            this.Load += RemoteMonitorForm_Load;

            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
        }

        private void InitializeComponent()
        {
            this.lblStatus = new Label();
            this.btnExit = new Button();
            this.SuspendLayout();

            this.lblStatus.AutoSize = true;
            this.lblStatus.BackColor = System.Drawing.Color.FromArgb(128, 0, 0, 0);
            this.lblStatus.ForeColor = System.Drawing.Color.Lime;
            this.lblStatus.Location = new System.Drawing.Point(10, 10);
            this.lblStatus.Text = "状态: 连接中...";

            this.btnExit.BackColor = System.Drawing.Color.Red;
            this.btnExit.ForeColor = System.Drawing.Color.White;
            this.btnExit.FlatStyle = FlatStyle.Flat;
            this.btnExit.Location = new System.Drawing.Point(10, 40);
            this.btnExit.Size = new System.Drawing.Size(100, 35);
            this.btnExit.Text = "退出 (ESC)";
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += BtnExit_Click;

            this.BackColor = System.Drawing.Color.Black;
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.btnExit);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += RemoteMonitorForm_KeyDown;

            this.Text = "远程监控 - 学生端画面";

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private async void RemoteMonitorForm_Load(object sender, EventArgs e)
        {
            cts = new CancellationTokenSource();
            bool connected = await ConnectToStudent();
            if (!connected)
            {
                MessageBox.Show("无法连接到学生端", "错误");
                this.Close();
                return;
            }

            _ = Task.Run(() => ReceiveScreenStream(cts.Token), cts.Token);
            lblStatus.Text = "状态: 正在监控学生端画面 (仅查看)";
        }

        private async Task<bool> ConnectToStudent()
        {
            try
            {
                tcpClient = new TcpClient();
                tcpClient.NoDelay = true;
                var connectTask = tcpClient.ConnectAsync(studentIP, tcpPort);
                if (await Task.WhenAny(connectTask, Task.Delay(3000)) != connectTask)
                    return false;

                stream = tcpClient.GetStream();
                byte[] command = Encoding.UTF8.GetBytes("REMOTE_MONITOR");
                await stream.WriteAsync(command, 0, command.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                return response == "MONITOR_READY";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"连接失败: {ex.Message}");
                return false;
            }
        }

        private async Task ReceiveScreenStream(CancellationToken token)
        {
            try
            {
                while (isRunning && !token.IsCancellationRequested)
                {
                    byte[] sizeBuffer = new byte[4];
                    int bytesRead = 0;
                    while (bytesRead < 4)
                    {
                        int read = await stream.ReadAsync(sizeBuffer, bytesRead, 4 - bytesRead, token);
                        if (read == 0) throw new Exception("连接断开");
                        bytesRead += read;
                    }

                    int imageSize = BitConverter.ToInt32(sizeBuffer, 0);
                    if (imageSize <= 0 || imageSize > 5 * 1024 * 1024)
                        continue;

                    byte[] imageData = new byte[imageSize];
                    bytesRead = 0;
                    while (bytesRead < imageSize)
                    {
                        int read = await stream.ReadAsync(imageData, bytesRead, imageSize - bytesRead, token);
                        if (read == 0) throw new Exception("连接断开");
                        bytesRead += read;
                    }

                    DisplayImage(imageData);
                    await Task.Delay(50, token);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"接收画面失败: {ex.Message}");
                this.Invoke(new Action(() => lblStatus.Text = "状态: 连接已断开"));
            }
        }

        private void DisplayImage(byte[] imageData)
        {
            this.Invoke(new Action(() =>
            {
                using (MemoryStream ms = new MemoryStream(imageData))
                {
                    Image img = Image.FromStream(ms);
                    if (this.BackgroundImage != null)
                        this.BackgroundImage.Dispose();
                    this.BackgroundImage = img;
                    this.BackgroundImageLayout = ImageLayout.Zoom;
                }
            }));
        }

        private void RemoteMonitorForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                StopMonitor();
                this.Close();
            }
        }

        private void BtnExit_Click(object sender, EventArgs e)
        {
            StopMonitor();
            this.Close();
        }

        private void RemoteMonitorForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopMonitor();
        }

        private void StopMonitor()
        {
            isRunning = false;
            cts?.Cancel();

            try
            {
                if (stream != null)
                {
                    byte[] stopCmd = Encoding.UTF8.GetBytes("MONITOR_STOP\n");
                    stream.Write(stopCmd, 0, stopCmd.Length);
                }
                stream?.Close();
                tcpClient?.Close();
            }
            catch { }
        }
    }
}