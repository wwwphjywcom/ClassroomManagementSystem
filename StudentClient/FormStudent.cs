using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StudentClient
{
    public partial class FormStudent : Form
    {
        private UdpClient udpBroadcaster;
        private TcpListener tcpListener;
        private CancellationTokenSource cts;
        private string localIP = "";
        private TcpClient currentTeacher;
        private NetworkStream currentStream;
        private bool isRemoteControlling = false;
        private CancellationTokenSource remoteControlCts;
        private const int BROADCAST_PORT = 45678;
        private const int TCP_PORT = 45679;

        // Windows API 鼠标事件
        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern void SetCursorPos(int x, int y);

        // Windows API 键盘事件
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        // Windows API 获取屏幕尺寸
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;

        private const uint KEYEVENTF_KEYDOWN = 0x0000;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private int screenWidth;
        private int screenHeight;

        public FormStudent()
        {
            InitializeComponent();
            screenWidth = GetSystemMetrics(SM_CXSCREEN);
            screenHeight = GetSystemMetrics(SM_CYSCREEN);
        }

        private void FormStudent_Load(object sender, EventArgs e)
        {
            localIP = GetLocalIPv4();
            lblMyIP.Text = $"IP: {localIP} (分辨率: {screenWidth}x{screenHeight})";
            lblStatus.Text = "状态：正在广播...";
            cts = new CancellationTokenSource();

            _ = Task.Run(() => StartUdpBroadcast(cts.Token), cts.Token);
            _ = Task.Run(() => StartTcpListener(cts.Token), cts.Token);

            lblStatus.Text = "状态：就绪 (等待教师)";
        }

        private string GetLocalIPv4()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    return ip.ToString();
            }
            return "127.0.0.1";
        }

        private async Task StartUdpBroadcast(CancellationToken token)
        {
            using (udpBroadcaster = new UdpClient())
            {
                udpBroadcaster.EnableBroadcast = true;
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        string message = $"STUDENT|{localIP}|{Environment.MachineName}|{screenWidth}|{screenHeight}";
                        byte[] data = Encoding.UTF8.GetBytes(message);
                        await udpBroadcaster.SendAsync(data, data.Length, "255.255.255.255", BROADCAST_PORT);
                        await Task.Delay(3000, token);
                    }
                    catch (TaskCanceledException) { break; }
                    catch (Exception ex) { Console.WriteLine($"广播出错: {ex.Message}"); }
                }
            }
        }

        private async Task StartTcpListener(CancellationToken token)
        {
            tcpListener = new TcpListener(IPAddress.Any, TCP_PORT);
            tcpListener.Start();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await tcpListener.AcceptTcpClientAsync();
                    client.NoDelay = true;
                    currentTeacher = client;
                    _ = Task.Run(() => HandleClient(client, token), token);
                }
                catch (TaskCanceledException) { break; }
                catch (Exception ex) { Console.WriteLine($"TCP 监听出错: {ex.Message}"); }
            }
            tcpListener.Stop();
        }

        private async Task HandleClient(TcpClient client, CancellationToken token)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    // 保持连接持续读取命令
                    while (!token.IsCancellationRequested && client.Connected)
                    {
                        byte[] buffer = new byte[4096];
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                        if (bytesRead == 0) break;

                        string command = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        Console.WriteLine($"[学生端] 收到命令: {command}");

                        await ExecuteCommand(command, stream, client);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理命令出错: {ex.Message}");
            }
            finally
            {
                currentTeacher = null;
                currentStream = null;
                isRemoteControlling = false;
                remoteControlCts?.Cancel();
                this.Invoke(new Action(() =>
                {
                    lblStatus.Text = "状态：就绪 (等待教师)";
                    lblStatus.ForeColor = System.Drawing.Color.Black;
                }));
            }
        }

        private async Task ExecuteCommand(string command, NetworkStream stream, TcpClient client)
        {
            this.Invoke(new Action(() => { lblStatus.Text = "状态：执行命令中..."; }));

            try
            {
                if (command.StartsWith("SHOWMESSAGE|"))
                {
                    string message = command.Substring("SHOWMESSAGE|".Length);
                    await ShowMessageBox(message);
                }
                else if (command == "SCREENSHOT")
                {
                    await SendScreenshot(stream);
                }
                else if (command == "REMOTE_CONTROL_FULL")
                {
                    await StartFullRemoteControl(stream, client);
                }
                else if (command == "REMOTE_STOP")
                {
                    isRemoteControlling = false;
                    remoteControlCts?.Cancel();
                }
                else if (command.StartsWith("MOUSE_MOVE|"))
                {
                    if (isRemoteControlling)
                        await HandleMouseMove(command);
                }
                else if (command.StartsWith("MOUSE_CLICK|"))
                {
                    if (isRemoteControlling)
                        await HandleMouseClick(command);
                }
                else if (command.StartsWith("KEY_DOWN|"))
                {
                    if (isRemoteControlling)
                        await HandleKeyDown(command);
                }
            }
            catch (Exception ex) { Console.WriteLine($"执行命令出错: {ex.Message}"); }
            finally
            {
                this.Invoke(new Action(() =>
                {
                    if (!isRemoteControlling)
                        lblStatus.Text = "状态：就绪 (等待教师)";
                }));
            }
        }

        private async Task StartFullRemoteControl(NetworkStream stream, TcpClient client)
        {
            currentStream = stream;
            isRemoteControlling = true;
            remoteControlCts = new CancellationTokenSource();

            string readyMsg = $"REMOTE_FULL_READY|{screenWidth}|{screenHeight}";
            byte[] response = Encoding.UTF8.GetBytes(readyMsg);
            await stream.WriteAsync(response, 0, response.Length);

            this.Invoke(new Action(() =>
            {
                lblStatus.Text = "状态：远程控制中...";
                lblStatus.ForeColor = System.Drawing.Color.Red;
            }));

            await SendScreenStream(stream, remoteControlCts.Token);
        }

        private async Task SendScreenStream(NetworkStream stream, CancellationToken token)
        {
            try
            {
                while (isRemoteControlling && !token.IsCancellationRequested)
                {
                    byte[] screenshotData = CaptureScreen();

                    byte[] sizeData = BitConverter.GetBytes(screenshotData.Length);
                    await stream.WriteAsync(sizeData, 0, 4, token);

                    await stream.WriteAsync(screenshotData, 0, screenshotData.Length, token);

                    await Task.Delay(66, token);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"发送屏幕流失败: {ex.Message}");
                isRemoteControlling = false;
            }
        }

        private byte[] CaptureScreen()
        {
            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);
                }

                using (MemoryStream ms = new MemoryStream())
                {
                    long quality = 60L;
                    System.Drawing.Imaging.EncoderParameters encoderParams = new System.Drawing.Imaging.EncoderParameters(1);
                    encoderParams.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);

                    ImageCodecInfo jpegCodec = GetEncoderInfo("image/jpeg");
                    if (jpegCodec != null)
                    {
                        bitmap.Save(ms, jpegCodec, encoderParams);
                    }
                    else
                    {
                        bitmap.Save(ms, ImageFormat.Png);
                    }

                    return ms.ToArray();
                }
            }
        }

        private ImageCodecInfo GetEncoderInfo(string mimeType)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
            foreach (var codec in codecs)
                if (codec.MimeType == mimeType)
                    return codec;
            return null;
        }

        private async Task HandleMouseMove(string command)
        {
            string[] parts = command.Split('|');
            if (parts.Length >= 3)
            {
                if (int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int y))
                {
                    x = Math.Max(0, Math.Min(x, screenWidth - 1));
                    y = Math.Max(0, Math.Min(y, screenHeight - 1));
                    SetCursorPos(x, y);
                }
            }
            await Task.CompletedTask;
        }

        private async Task HandleMouseClick(string command)
        {
            string[] parts = command.Split('|');
            if (parts.Length >= 4)
            {
                if (int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int y))
                {
                    string button = parts[3];

                    x = Math.Max(0, Math.Min(x, screenWidth - 1));
                    y = Math.Max(0, Math.Min(y, screenHeight - 1));

                    SetCursorPos(x, y);
                    await Task.Delay(10);

                    if (button == "LEFT")
                    {
                        mouse_event(MOUSEEVENTF_LEFTDOWN, x, y, 0, UIntPtr.Zero);
                        await Task.Delay(30);
                        mouse_event(MOUSEEVENTF_LEFTUP, x, y, 0, UIntPtr.Zero);
                    }
                    else if (button == "RIGHT")
                    {
                        mouse_event(MOUSEEVENTF_RIGHTDOWN, x, y, 0, UIntPtr.Zero);
                        await Task.Delay(30);
                        mouse_event(MOUSEEVENTF_RIGHTUP, x, y, 0, UIntPtr.Zero);
                    }
                }
            }
        }

        private async Task HandleKeyDown(string command)
        {
            string[] parts = command.Split('|');
            if (parts.Length >= 2)
            {
                if (int.TryParse(parts[1], out int keyCode))
                {
                    keybd_event((byte)keyCode, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                    await Task.Delay(30);
                    keybd_event((byte)keyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                }
            }
        }

        private async Task SendScreenshot(NetworkStream stream)
        {
            try
            {
                byte[] imageData = CaptureScreen();
                string header = $"SCREENSHOT_RESPONSE|{imageData.Length}|";
                byte[] headerData = Encoding.UTF8.GetBytes(header);

                await stream.WriteAsync(headerData, 0, headerData.Length);
                await stream.WriteAsync(imageData, 0, imageData.Length);
            }
            catch (Exception ex) { Console.WriteLine($"截图失败: {ex.Message}"); }
        }

        private async Task ShowMessageBox(string message)
        {
            this.Invoke(new Action(() =>
            {
                MessageBox.Show(this, message, "教师通知", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }));
            await Task.CompletedTask;
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            cts?.Cancel();
            remoteControlCts?.Cancel();
            tcpListener?.Stop();
            udpBroadcaster?.Close();
            Application.Exit();
        }

        private void FormStudent_FormClosing(object sender, FormClosingEventArgs e)
        {
            cts?.Cancel();
            remoteControlCts?.Cancel();
            tcpListener?.Stop();
            udpBroadcaster?.Close();
        }
    }
}