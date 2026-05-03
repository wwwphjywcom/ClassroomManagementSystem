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
    public partial class RemoteControlForm : Form
    {
        private string studentIP;
        private int tcpPort;
        private TcpClient tcpClient;
        private NetworkStream stream;
        private bool isRunning = true;
        private CancellationTokenSource cts;

        private int studentScreenWidth;
        private int studentScreenHeight;

        private Label lblMousePos;
        private Label lblStatus;
        private Button btnExit;

        public RemoteControlForm(string ip, int port, int screenWidth, int screenHeight)
        {
            studentIP = ip;
            tcpPort = port;
            studentScreenWidth = screenWidth;
            studentScreenHeight = screenHeight;
            InitializeComponent();
            this.FormClosing += RemoteControlForm_FormClosing;
            this.Load += RemoteControlForm_Load;

            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
        }

        private void InitializeComponent()
        {
            this.lblMousePos = new Label();
            this.lblStatus = new Label();
            this.btnExit = new Button();
            this.SuspendLayout();

            this.lblMousePos.AutoSize = true;
            this.lblMousePos.BackColor = System.Drawing.Color.FromArgb(128, 0, 0, 0);
            this.lblMousePos.ForeColor = System.Drawing.Color.White;
            this.lblMousePos.Location = new System.Drawing.Point(10, 10);
            this.lblMousePos.Text = "鼠标坐标: (0,0)";

            this.lblStatus.AutoSize = true;
            this.lblStatus.BackColor = System.Drawing.Color.FromArgb(128, 0, 0, 0);
            this.lblStatus.ForeColor = System.Drawing.Color.Lime;
            this.lblStatus.Location = new System.Drawing.Point(10, 35);
            this.lblStatus.Text = "状态: 连接中...";

            this.btnExit.BackColor = System.Drawing.Color.Red;
            this.btnExit.ForeColor = System.Drawing.Color.White;
            this.btnExit.FlatStyle = FlatStyle.Flat;
            this.btnExit.Location = new System.Drawing.Point(10, 60);
            this.btnExit.Size = new System.Drawing.Size(100, 35);
            this.btnExit.Text = "退出 (ESC)";
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += BtnExit_Click;

            this.BackColor = System.Drawing.Color.Black;
            this.Controls.Add(this.lblMousePos);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.btnExit);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += RemoteControlForm_KeyDown;
            this.MouseMove += RemoteControlForm_MouseMove;
            this.MouseClick += RemoteControlForm_MouseClick;

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private async void RemoteControlForm_Load(object sender, EventArgs e)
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
            lblStatus.Text = "状态: 已连接，移动鼠标/点击即可控制";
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
                byte[] command = Encoding.UTF8.GetBytes("REMOTE_CONTROL_FULL");
                await stream.WriteAsync(command, 0, command.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                Console.WriteLine($"[教师端] 连接响应: {response}");
                return response.StartsWith("REMOTE_FULL_READY");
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

        private void SendMouseCommand(int clientX, int clientY, string type, string button = "")
        {
            if (stream == null || !isRunning) return;

            Rectangle imageRect = GetImageDisplayRect();
            if (!imageRect.Contains(clientX, clientY)) return;

            double xRatio = (double)(clientX - imageRect.X) / imageRect.Width;
            double yRatio = (double)(clientY - imageRect.Y) / imageRect.Height;

            int screenX = (int)(xRatio * studentScreenWidth);
            int screenY = (int)(yRatio * studentScreenHeight);
            screenX = Math.Max(0, Math.Min(screenX, studentScreenWidth - 1));
            screenY = Math.Max(0, Math.Min(screenY, studentScreenHeight - 1));

            string command;
            if (type == "MOVE")
            {
                command = $"MOUSE_MOVE|{screenX}|{screenY}\n";
                this.Invoke(new Action(() => lblMousePos.Text = $"鼠标坐标: ({screenX}, {screenY})"));
            }
            else
            {
                command = $"MOUSE_CLICK|{screenX}|{screenY}|{button}\n";
            }

            try
            {
                byte[] data = Encoding.UTF8.GetBytes(command);
                stream.Write(data, 0, data.Length);
                Console.WriteLine($"[教师端] 发送: {command.Trim()}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送失败: {ex.Message}");
            }
        }

        private Rectangle GetImageDisplayRect()
        {
            if (this.BackgroundImage == null)
                return this.ClientRectangle;

            int imgWidth = this.BackgroundImage.Width;
            int imgHeight = this.BackgroundImage.Height;
            int formWidth = this.ClientSize.Width;
            int formHeight = this.ClientSize.Height;

            double imgAspect = (double)imgWidth / imgHeight;
            double formAspect = (double)formWidth / formHeight;

            int drawWidth, drawHeight, drawX, drawY;

            if (imgAspect > formAspect)
            {
                drawWidth = formWidth;
                drawHeight = (int)(formWidth / imgAspect);
                drawX = 0;
                drawY = (formHeight - drawHeight) / 2;
            }
            else
            {
                drawWidth = (int)(formHeight * imgAspect);
                drawHeight = formHeight;
                drawX = (formWidth - drawWidth) / 2;
                drawY = 0;
            }

            return new Rectangle(drawX, drawY, drawWidth, drawHeight);
        }

        private void RemoteControlForm_MouseMove(object sender, MouseEventArgs e)
        {
            SendMouseCommand(e.X, e.Y, "MOVE");
        }

        private void RemoteControlForm_MouseClick(object sender, MouseEventArgs e)
        {
            string button = e.Button == MouseButtons.Left ? "LEFT" : "RIGHT";
            SendMouseCommand(e.X, e.Y, "CLICK", button);
        }

        private void RemoteControlForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                StopControl();
                this.Close();
                return;
            }

            if (stream == null || !isRunning) return;

            string command = $"KEY_DOWN|{(int)e.KeyCode}\n";
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(command);
                stream.Write(data, 0, data.Length);
                Console.WriteLine($"[教师端] 发送按键: {e.KeyCode}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送按键失败: {ex.Message}");
            }
        }

        private void BtnExit_Click(object sender, EventArgs e)
        {
            StopControl();
            this.Close();
        }

        private void RemoteControlForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopControl();
        }

        private void StopControl()
        {
            isRunning = false;
            cts?.Cancel();

            try
            {
                if (stream != null)
                {
                    byte[] stopCmd = Encoding.UTF8.GetBytes("REMOTE_STOP\n");
                    stream.Write(stopCmd, 0, stopCmd.Length);
                }
                stream?.Close();
                tcpClient?.Close();
            }
            catch { }
        }
    }
}