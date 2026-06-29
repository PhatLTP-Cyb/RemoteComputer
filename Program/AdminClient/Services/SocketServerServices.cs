#nullable disable
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.SignalR;
using AdminClient.Hubs;


namespace AdminClient.Services
{
    public class SocketServerService : BackgroundService
    {
        private readonly int _port = 8888;
        private TcpListener _listener;
        private readonly IHubContext<AgentHub> _hubContext;
        
        // TỪ ĐIỂN LƯU DANH SÁCH AGENT: [IP] -> [Client]
        public ConcurrentDictionary<string, TcpClient> ConnectedAgents = new ConcurrentDictionary<string, TcpClient>();

        public SocketServerService(IHubContext<AgentHub> hubContext)
        {
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _listener = new TcpListener(IPAddress.Any, _port);
            _listener.Start();
            Console.WriteLine($"[SOCKET] Đang lắng nghe port {_port}...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync(stoppingToken);
                    
                    // Lấy IP của Agent vừa kết nối
                    string agentIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
                    
                    // Lưu vào danh sách (Nếu trùng IP thì update cái mới)
                    ConnectedAgents.AddOrUpdate(agentIp, client, (key, oldVal) => client);
                    
                    Console.WriteLine($"[NEW AGENT] IP: {agentIp}");
                    
                    // Thông báo cho Web biết có Agent mới + Gửi danh sách IP
                    await NotifyAgentList();
                    await _hubContext.Clients.All.SendAsync("ReceiveSystemMessage", $"Agent {agentIp} đã kết nối!");

                    // Tạo luồng đọc riêng cho Agent này
                    _ = ReadDataFromAgent(client, agentIp, stoppingToken);
                }
                catch (Exception ex) { Console.WriteLine(ex.Message); }
            }
        }

        private async Task ReadDataFromAgent(TcpClient client, string ip, CancellationToken token)
        {
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[4096];

            try
            {
                while (client.Connected && !token.IsCancellationRequested)
                {
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                    if (bytesRead == 0) break;

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    
                    // Gửi dữ liệu lên Web (kèm theo IP để Web biết tin này của ai)
                    // Format: IP|Nội_Dung
                    await _hubContext.Clients.All.SendAsync("ReceiveAgentData", $"{ip}|{message}");
                }
            }
            catch { }
            finally
            {
                // Xóa khỏi danh sách khi ngắt kết nối
                ConnectedAgents.TryRemove(ip, out _);
                await NotifyAgentList(); // Cập nhật lại danh sách trên Web
                await _hubContext.Clients.All.SendAsync("ReceiveSystemMessage", $"Agent {ip} đã thoát.");
                client.Close();
            }
        }

        // Hàm gửi danh sách các IP đang online lên Web
        public async Task NotifyAgentList()
        {
            var ipList = ConnectedAgents.Keys.ToList();
            await _hubContext.Clients.All.SendAsync("UpdateAgentList", ipList);
        }

        // Hàm gửi lệnh ĐÍCH DANH tới IP cụ thể
        public string SendCommandToTarget(string targetIp, string command)
        {
            if (string.IsNullOrEmpty(targetIp)) return "Lỗi: Chưa nhập IP!";

            if (ConnectedAgents.TryGetValue(targetIp, out TcpClient client))
            {
                if (client.Connected)
                {
                    try
                    {
                        byte[] data = Encoding.UTF8.GetBytes(command);
                        client.GetStream().Write(data, 0, data.Length);
                        return $"Đã gửi tới {targetIp}: {command}";
                    }
                    catch (Exception ex) { return $"Lỗi gửi: {ex.Message}"; }
                }
            }
            return $"Lỗi: Không tìm thấy Agent có IP {targetIp}";
        }
    }
}