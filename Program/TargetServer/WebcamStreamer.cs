using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using AForge.Video;
using AForge.Video.DirectShow;


namespace TargerServer.Services
{
    public static class WebcamStreamer
    {
        private static FilterInfoCollection _videoDevices;
        private static VideoCaptureDevice _videoSource;
        public static event Action<string> OnFrameCaptured;

        // Biến để giới hạn FPS (Tránh gửi quá nhanh gây lag)
        private static DateTime _lastFrameTime = DateTime.MinValue;
        private const int TARGET_FPS = 10; // Chỉ gửi 10 hình/giây (đủ mượt để xem)
        private const int INTERVAL_MS = 1000 / TARGET_FPS;

        public static void Start()
        {
            try 
            {
                _videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (_videoDevices.Count == 0) return;

                _videoSource = new VideoCaptureDevice(_videoDevices[0].MonikerString);
                _videoSource.NewFrame += new NewFrameEventHandler(Video_NewFrame);
                _videoSource.Start();
                Console.WriteLine("[WEBCAM] Đã bật (Mode: Optimized).");
            }
            catch (Exception ex) { Console.WriteLine($"[WEBCAM ERROR] {ex.Message}"); }
        }

        public static void Stop()
        {
            if (_videoSource != null && _videoSource.IsRunning)
            {
                _videoSource.SignalToStop();
                _videoSource.WaitForStop();
                _videoSource = null;
                Console.WriteLine("[WEBCAM] Đã tắt.");
            }
        }

        private static void Video_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            // 1. Giới hạn FPS: Nếu chưa đủ thời gian nghỉ thì bỏ qua frame này
            if ((DateTime.Now - _lastFrameTime).TotalMilliseconds < INTERVAL_MS) return;
            _lastFrameTime = DateTime.Now;

            try
            {
                // Clone ảnh gốc từ Webcam
                using (Bitmap original = (Bitmap)eventArgs.Frame.Clone()) 
                {
                    // 2. Resize ảnh xuống kích thước nhỏ (320x240 hoặc 480x360)
                    // Kích thước nhỏ giúp truyền qua mạng cực nhanh và không bị lag
                    using (Bitmap resized = new Bitmap(original, new Size(320, 240)))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            // 3. Nén JPEG chất lượng thấp (30-40%)
                            ImageCodecInfo jpgEncoder = GetEncoder(ImageFormat.Jpeg);
                            System.Drawing.Imaging.Encoder myEncoder = System.Drawing.Imaging.Encoder.Quality;
                            EncoderParameters myEncoderParameters = new EncoderParameters(1);
                            myEncoderParameters.Param[0] = new EncoderParameter(myEncoder, 30L); 

                            resized.Save(ms, jpgEncoder, myEncoderParameters);
                            
                            byte[] byteImage = ms.ToArray();
                            string base64 = Convert.ToBase64String(byteImage);

                            OnFrameCaptured?.Invoke(base64);
                        }
                    }
                }
            }
            catch { }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();
            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == format.Guid) return codec;
            }
            return null;
        }
    }
}