using System;
using System.Net;
using System.Net.Sockets;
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
        private const int BROADCAST_PORT = 45678;  // UDP 广播端口
        private const int TCP_PORT = 45679;         // TCP 命令端口

        public FormStudent()
        {
            InitializeComponent();
        }

        private void FormStudent_Load(object sender, EventArgs e)
        {
            localIP = GetLocalIPv4();
            lblMyIP.Text = $"IP: {localIP}";
            lblStatus.Text = "状态：正在广播...";
            cts = new CancellationTokenSource();

            // 启动 UDP 广播
            _ = Task.Run(() => StartUdpBroadcast(cts.Token), cts.Token);

            // 启动 TCP 监听（用于接收教师命令）
            _ = Task.Run(() => StartTcpListener(cts.Token), cts.Token);

            lblStatus.Text = "状态：就绪 (等待教师)";
        }

        /// <summary>
        /// 获取本机 IPv4 地址
        /// </summary>
        private string GetLocalIPv4()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "127.0.0.1";
        }

        /// <summary>
        /// 启动 UDP 广播，每3秒发送一次在线信息
        /// </summary>
        private async Task StartUdpBroadcast(CancellationToken token)
        {
            using (udpBroadcaster = new UdpClient())
            {
                udpBroadcaster.EnableBroadcast = true;
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        string message = $"STUDENT|{localIP}|{Environment.MachineName}";
                        byte[] data = Encoding.UTF8.GetBytes(message);
                        await udpBroadcaster.SendAsync(data, data.Length, "255.255.255.255", BROADCAST_PORT);

                        // 每 3 秒广播一次
                        await Task.Delay(3000, token);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"广播出错: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 启动 TCP 监听，接收教师端的命令
        /// </summary>
        private async Task StartTcpListener(CancellationToken token)
        {
            tcpListener = new TcpListener(IPAddress.Any, TCP_PORT);
            tcpListener.Start();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    // 接受客户端连接
                    var client = await tcpListener.AcceptTcpClientAsync();
                    // 处理连接（不等待，避免阻塞）
                    _ = Task.Run(() => HandleClient(client, token), token);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"TCP 监听出错: {ex.Message}");
                }
            }

            tcpListener.Stop();
        }

        /// <summary>
        /// 处理教师端发送的命令
        /// </summary>
        private async Task HandleClient(TcpClient client, CancellationToken token)
        {
            try
            {
                using (client)
                using (var stream = client.GetStream())
                {
                    byte[] buffer = new byte[4096];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                    string command = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    // 解析命令并执行
                    await ExecuteCommand(command);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理命令出错: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行教师端发送的命令
        /// </summary>
        private async Task ExecuteCommand(string command)
        {
            // 更新UI（需要在UI线程上执行）
            this.Invoke(new Action(() =>
            {
                lblStatus.Text = $"状态：执行命令中...";
            }));

            try
            {
                if (command.StartsWith("SHOWMESSAGE|"))
                {
                    string message = command.Substring("SHOWMESSAGE|".Length);
                    await ShowMessageBox(message);
                }
                else if (command == "PING")
                {
                    // 响应 ping，用于检测连接
                    await SendResponse("PONG");
                }
                else
                {
                    Console.WriteLine($"未知命令: {command}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"执行命令出错: {ex.Message}");
            }
            finally
            {
                // 更新UI（需要在UI线程上执行）
                this.Invoke(new Action(() =>
                {
                    lblStatus.Text = "状态：就绪 (等待教师)";
                }));
            }
        }

        /// <summary>
        /// 显示消息框
        /// </summary>
        private async Task ShowMessageBox(string message)
        {
            // 在UI线程上显示消息框
            this.Invoke(new Action(() =>
            {
                MessageBox.Show(this, message, "教师通知", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }));
            await Task.CompletedTask;
        }

        /// <summary>
        /// 发送响应到教师端（用于需要回复的命令）
        /// </summary>
        private async Task SendResponse(string response)
        {
            // 注意：这个方法需要知道教师端的IP和端口
            // 目前先留空，后续完善
            await Task.CompletedTask;
        }

        /// <summary>
        /// 退出程序
        /// </summary>
        private void btnExit_Click(object sender, EventArgs e)
        {
            cts?.Cancel();
            tcpListener?.Stop();
            udpBroadcaster?.Close();
            Application.Exit();
        }

        /// <summary>
        /// 窗体关闭时的清理
        /// </summary>
        private void FormStudent_FormClosing(object sender, FormClosingEventArgs e)
        {
            cts?.Cancel();
            tcpListener?.Stop();
            udpBroadcaster?.Close();
        }
    }
}