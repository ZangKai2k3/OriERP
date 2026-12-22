using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using OriERP.DataAccess;
using OriERP.Forms;
using OriERP.Services;

namespace OriERP
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            KhoiDong();
        }

        private static void KhoiDong()
        {
            var tiengViet = CultureInfo.GetCultureInfo("vi-VN");
            Thread.CurrentThread.CurrentCulture = tiengViet;
            Thread.CurrentThread.CurrentUICulture = tiengViet;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var database = new DbHelper();
                var files = new FileStorageService();
                using (var app = new FrmMain(new CatalogRepository(database, files),
                    new RentalRepository(database), new AuditRepository(database), new BaoCaoRepository(database), files))
                    Application.Run(app);
            }
            catch (Exception error)
            {
                Ui.BaoLoi(error);
            }
        }
    }
}
