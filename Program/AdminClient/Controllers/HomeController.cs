using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace AdminClient.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult SendCommand(string targetIp, string command, string argument)
        {
            if (string.IsNullOrEmpty(targetIp)) return Content("❌ Lỗi: Vui lòng nhập IP!");

            string fullCommand = $"{command}:{argument}";

            try
            {
                using (TcpClient client = new TcpClient())
                {
                    client.ReceiveTimeout = 5000; 
                    client.Connect(targetIp, 8888);

                    if (client.Connected)
                    {
                        NetworkStream stream = client.GetStream();
                        
                        // 1. Gửi lệnh
                        byte[] data = Encoding.UTF8.GetBytes(fullCommand);
                        stream.Write(data, 0, data.Length);

                        // 2. Đọc phản hồi (SỬA ĐỔI QUAN TRỌNG)
                        // Dùng MemoryStream để hứng toàn bộ dữ liệu, dù lớn đến mấy
                        using (MemoryStream ms = new MemoryStream())
                        {
                            // CopyTo sẽ đọc liên tục cho đến khi Server bên kia đóng kết nối
                            stream.CopyTo(ms);
                            
                            byte[] responseBytes = ms.ToArray();
                            string response = Encoding.UTF8.GetString(responseBytes);

                            return Content(response);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"❌ Lỗi: {ex.Message}");
            }

            return Content("Lỗi không xác định.");
        }
    }
}