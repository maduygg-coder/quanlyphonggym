global using BLL;
global using DAL;
global using static GUI.Style;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
namespace GUI;
static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GymManagerVN");
        Directory.CreateDirectory(folder);
        var services = new ServiceCollection();
        services.AddSingleton<IRepository>(new Repository(Path.Combine(folder, "gym.db"), Environment.GetEnvironmentVariable("GYM_SQL")));
        services.AddSingleton<GymService>();
        using var provider = services.BuildServiceProvider();
        var service = provider.GetRequiredService<GymService>();
        while (true)
        {
            using var login = new FrmLogin(service);
            if (login.ShowDialog() != DialogResult.OK) break;
            using var main = new FrmMain(service);
            Application.Run(main);
            if (!main.Logout) break;
        }
    }
}
static class Style
{
    public static Color Ink = Color.FromArgb(19, 23, 24), Card = Color.FromArgb(34, 40, 41),
        Lime = Color.FromArgb(183, 240, 83), Muted = Color.FromArgb(181, 194, 192);
    public static T Put<T>(this Control parent, T c, int x, int y, int w, int h) where T : Control
    {
        parent.Controls.Add(c); c.SetBounds(x, y, w, h); return c;
    }
    public static Label Txt(this Control parent, string s, int x, int y, int w = 220, int size = 10, Color? color = null, int h = 32) =>
        parent.Put(new Label { Text = s, UseMnemonic = false, ForeColor = color ?? Color.White, Font = new Font("Segoe UI", size, size >= 13 ? FontStyle.Bold : FontStyle.Regular), TextAlign = ContentAlignment.MiddleLeft }, x, y, w, h);
    public static Button Btn(this Control parent, string s, int x, int y, int w, Func<Task> action, bool primary = false)
    {
        var b = parent.Put(new Button
        {
            Text = s,
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Lime : Card,
            ForeColor = primary ? Ink : Color.White,
            Cursor = Cursors.Hand
        }, x, y, w, 40);
        b.FlatAppearance.BorderSize = 0;
        b.Click += async (_, _) =>
        {
            var form = b;
            try { form.Enabled = false; await action(); }
            catch (Exception e) { MessageBox.Show(e.GetBaseException().Message, "Kiểm tra dữ liệu"); }
            finally { if (!form.IsDisposed) form.Enabled = true; }
        };
        return b;
    }
    public static TextBox Input(this Control p, int x, int y, int w, string value = "") =>
        p.Put(new TextBox { Text = value, MaxLength = 150, Font = new Font("Segoe UI", 12) }, x, y, w, 32);
    public static DateTimePicker Date(this Control p, int x, int y, DateTime d) =>
        p.Put(new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = d }, x, y, 170, 32);
    public static DataGridView Grid(this Control p, int y)
    {
        var g = p.Put(new DataGridView
        {
            BackgroundColor = Ink,
            BorderStyle = BorderStyle.None,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            EnableHeadersVisualStyles = false,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Ink,
            ColumnHeadersHeight = 42,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        }, 32, y, 830, 580 - y);
        g.RowTemplate.Height = 42;
        g.DefaultCellStyle = new() { BackColor = Card, ForeColor = Color.White, SelectionBackColor = Color.FromArgb(58, 79, 50), SelectionForeColor = Lime, Padding = new Padding(4, 0, 0, 0) };
        g.ColumnHeadersDefaultCellStyle = new() { BackColor = Ink, ForeColor = Muted, SelectionBackColor = Ink };
        return g;
    }
    public static string Money(long n) => n.ToString("N0") + " đ";
    public static bool Confirm(string s) => MessageBox.Show(s, "Gym Manager", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
class Screen : Form
{
    public Screen()
    {
        Font = new Font("Segoe UI", 10); BackColor = Ink; ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false; Text = "Gym Manager"; AutoScaleMode = AutoScaleMode.None;
    }
}
class FrmLogin : Screen
{
    public FrmLogin(GymService service)
    {
        ClientSize = new(430, 440);
        this.Txt("GYM  /  MANAGER", 44, 36, 350, 22, Lime, 52);
        this.Txt("Đăng nhập quản lý", 46, 91, 320, 13);
        this.Txt("Tên đăng nhập", 46, 150, 300, 10, Muted);
        var name = this.Input(46, 185, 332, "admin");
        this.Txt("Mật khẩu", 46, 227, 300, 10, Muted);
        var pass = this.Input(46, 262, 332); pass.UseSystemPasswordChar = true;
        AcceptButton = this.Btn("Đăng nhập   →", 46, 330, 332, async () =>
        {
            await service.Init(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GYM_SQL")));
            if (await service.Login(name.Text.Trim(), pass.Text)) DialogResult = DialogResult.OK;
            else MessageBox.Show("Sai tài khoản hoặc mật khẩu.");
        }, true);
        Shown += (_, _) => pass.Focus();
    }
}
