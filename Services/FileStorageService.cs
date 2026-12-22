using System;
using System.Configuration;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text.RegularExpressions;

namespace OriERP.Services
{
    internal sealed class FileStorageService
    {
        private readonly string root;

        public FileStorageService()
        {
            var configured = ConfigurationManager.AppSettings["DataRoot"];
            root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configured ?? ""));
        }

        public string LuuAnhAo(string source, string code)
        {
            if (!Regex.IsMatch(code, @"\AORI[0-9]{4}\z")) throw new ArgumentException("Mã áo không hợp lệ.");
            return LuuAnhJpeg(source, Path.Combine("Images", "AoDai", code + "_" + Guid.NewGuid().ToString("N") + ".jpg"));
        }

        public string LuuAnhCanCuoc(string source, string cccd, bool front)
        {
            if (!Regex.IsMatch(cccd, @"\A[0-9]{12}\z")) throw new ArgumentException("CCCD phải có 12 chữ số.");
            return LuuAnhJpeg(source, Path.Combine("Images", "CCCD", Guid.NewGuid().ToString("N"),
                cccd + (front ? "_front.jpg" : "_back.jpg")));
        }

        public string LayDuongDanAnh(string relative)
        {
            if (String.IsNullOrWhiteSpace(relative)) return String.Empty;
            if (Path.IsPathRooted(relative)) throw new InvalidOperationException("Đường dẫn ảnh phải là đường dẫn tương đối.");
            var full = Path.GetFullPath(Path.Combine(root, relative));
            var imageRoot = Path.Combine(root, "Images") + Path.DirectorySeparatorChar;
            if (!full.StartsWith(imageRoot, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Đường dẫn ảnh nằm ngoài thư mục Images.");
            return full;
        }

        public static Bitmap TaoAnhXemTruoc(string path, int width, int height)
        {
            if (String.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            if (new FileInfo(path).Length > 30L * 1024 * 1024)
                throw new InvalidDataException("Ảnh phải nhỏ hơn hoặc bằng 30 MB.");
            using (var stream = File.OpenRead(path))
            using (var source = Image.FromStream(stream, true, true))
            {
                if ((long)source.Width * source.Height > 40000000)
                    throw new InvalidDataException("Độ phân giải ảnh tối đa là 40 megapixel.");
                var scale = Math.Min(1, Math.Min((double)width / source.Width, (double)height / source.Height));
                var result = new Bitmap(Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
                try
                {
                    using (var graphics = Graphics.FromImage(result))
                    {
                        graphics.Clear(Color.White);
                        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        graphics.DrawImage(source, 0, 0, result.Width, result.Height);
                    }
                    return result;
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
            }
        }

        private string LuuAnhJpeg(string source, string relative)
        {
            using (var image = TaoAnhXemTruoc(source, 2400, 2400))
            {
                if (image == null) throw new FileNotFoundException("Không tìm thấy ảnh đã chọn.", source);
                var target = LayDuongDanAnh(relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                var staging = target + ".tmp";
                try
                {
                    image.Save(staging, ImageFormat.Jpeg);
                    File.Move(staging, target);
                }
                finally
                {
                    if (File.Exists(staging)) File.Delete(staging);
                }
            }
            return relative;
        }
    }
}
