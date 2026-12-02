using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MetadataEditor;

public partial class MainWindow : Window
{
    private const string DateFormat = "dd.MM.yyyy HH:mm:ss";
    private static readonly string[] AcceptedFormats =
        { DateFormat, "dd.MM.yyyy HH:mm", "dd.MM.yyyy", "d.M.yyyy H:mm:ss", "d.M.yyyy H:mm", "d.M.yyyy" };

    private string? _path;
    private bool _isOffice;

    public MainWindow()
    {
        InitializeComponent();
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1])) LoadFile(args[1]);
    }

    // ---------- Încărcare ----------

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Alege fișierul", Filter = "Toate fișierele (*.*)|*.*" };
        if (dlg.ShowDialog(this) == true) LoadFile(dlg.FileName);
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0 && File.Exists(files[0]))
            LoadFile(files[0]);
    }

    private void Reload_Click(object sender, RoutedEventArgs e)
    {
        if (_path != null) LoadFile(_path);
    }

    private void LoadFile(string path)
    {
        try
        {
            var times = FileTimes.Read(path);
            _path = path;
            FileNameText.Text = Path.GetFileName(path);
            FilePathText.Text = path;

            FsCreated.Text = Fmt(times.Created);
            FsModified.Text = Fmt(times.Modified);
            FsAccessed.Text = Fmt(times.Accessed);

            _isOffice = OfficeMetadata.IsSupported(path);
            ClearOffice();
            if (_isOffice)
            {
                try
                {
                    var m = OfficeMetadata.Read(path);
                    DocAuthor.Text = m.Author ?? "";
                    DocLastModifiedBy.Text = m.LastModifiedBy ?? "";
                    DocTitle.Text = m.Title ?? "";
                    DocCompany.Text = m.Company ?? "";
                    DocRevision.Text = m.Revision ?? "";
                    DocCreated.Text = Fmt(m.Created);
                    DocModified.Text = Fmt(m.Modified);
                    if (m.TotalMinutes is int t)
                    {
                        DocHours.Text = (t / 60).ToString();
                        DocMinutes.Text = (t % 60).ToString();
                    }
                    OfficeNote.Text = "Aceste valori sunt salvate în interiorul documentului și apar în " +
                                      "Fișier → Informații (Word/Excel/PowerPoint) și în Proprietăți → Detalii (Explorer).";
                }
                catch (Exception ex)
                {
                    _isOffice = false;
                    OfficeNote.Text = "Nu am putut citi proprietățile documentului (este deschis în alt program sau e corupt?): " + ex.Message;
                }
                RestoreAccessTime(path, times.Accessed);
            }
            else
            {
                OfficeNote.Text = "Autorul și orele lucrate se pot modifica doar la documentele Office " +
                                  "(.docx, .xlsx, .pptx etc.). Pentru acest tip de fișier poți modifica doar datele de mai sus.";
            }

            OfficePanel.IsEnabled = _isOffice;
            EditorPanel.IsEnabled = ReloadButton.IsEnabled = ApplyButton.IsEnabled = true;
            SetStatus("Fișier încărcat.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Nu pot deschide fișierul:\n" + ex.Message, "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Citirea documentului actualizează „Ultima accesare” – o punem la loc.</summary>
    private static void RestoreAccessTime(string path, DateTime accessed)
    {
        try { FileTimes.WithWritable(path, () => File.SetLastAccessTime(path, accessed)); }
        catch { /* best effort */ }
    }

    private void ClearOffice()
    {
        foreach (var tb in new[] { DocAuthor, DocLastModifiedBy, DocTitle, DocCompany, DocRevision, DocCreated, DocModified, DocHours, DocMinutes })
            tb.Text = "";
    }

    // ---------- Butoane ajutătoare ----------

    private void Now_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string name } && FindName(name) is TextBox tb)
            tb.Text = Fmt(DateTime.Now);
    }

    private void CopyFromFs_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string name } && FindName(name) is TextBox tb)
            tb.Text = name == nameof(DocCreated) ? FsCreated.Text : FsModified.Text;
    }

    // ---------- Salvare ----------

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_path == null) return;

        // Validare
        if (!TryParseRequired(FsCreated, "Creat", out var created) ||
            !TryParseRequired(FsModified, "Ultima modificare", out var modified) ||
            !TryParseRequired(FsAccessed, "Ultima accesare", out var accessed))
            return;

        OfficeMetadata? meta = null;
        if (_isOffice)
        {
            if (!TryParseOptional(DocCreated, "Creat (în document)", out var docCreated) ||
                !TryParseOptional(DocModified, "Modificat (în document)", out var docModified) ||
                !TryParseTotalMinutes(out var totalMinutes))
                return;

            meta = new OfficeMetadata
            {
                Author = DocAuthor.Text,
                LastModifiedBy = DocLastModifiedBy.Text,
                Title = DocTitle.Text,
                Company = DocCompany.Text,
                Revision = DocRevision.Text,
                Created = docCreated,
                Modified = docModified,
                TotalMinutes = totalMinutes,
            };
        }

        try
        {
            string? backup = null;
            if (BackupCheck.IsChecked == true) backup = MakeBackup(_path);

            // Întâi conținutul documentului (scrierea schimbă datele fișierului)…
            if (meta != null) FileTimes.WithWritable(_path, () => meta.Write(_path));
            // …apoi datele din sistemul de fișiere.
            new FileTimes(created, modified, accessed).Write(_path);

            var path = _path;
            LoadFile(path);
            SetStatus("Salvat cu succes." + (backup != null ? $"  Copie de rezervă: {Path.GetFileName(backup)}" : ""));
        }
        catch (IOException ex)
        {
            MessageBox.Show(this, "Fișierul nu poate fi modificat. Este deschis în alt program?\n\n" + ex.Message,
                "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Eroare la salvare:\n" + ex.Message, "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string MakeBackup(string path)
    {
        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        var target = Path.Combine(dir, $"{name} (backup){ext}");
        for (int i = 2; File.Exists(target); i++)
            target = Path.Combine(dir, $"{name} (backup {i}){ext}");
        File.Copy(path, target);
        // Copia păstrează datele originale
        File.SetCreationTime(target, File.GetCreationTime(path));
        File.SetLastWriteTime(target, File.GetLastWriteTime(path));
        return target;
    }

    // ---------- Validare / formatare ----------

    private static string Fmt(DateTime? d) => d?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? "";

    private static bool TryParse(string text, out DateTime value) =>
        DateTime.TryParseExact(text.Trim(), AcceptedFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal, out value);

    private bool TryParseRequired(TextBox tb, string label, out DateTime value)
    {
        if (TryParse(tb.Text, out value)) return true;
        return Invalid(tb, $"Data „{label}” nu este validă. Folosește formatul {DateFormat.ToLower()}.");
    }

    private bool TryParseOptional(TextBox tb, string label, out DateTime? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(tb.Text)) return true;
        if (TryParse(tb.Text, out var v)) { value = v; return true; }
        return Invalid(tb, $"Data „{label}” nu este validă. Folosește formatul {DateFormat.ToLower()} sau las-o goală.");
    }

    private bool TryParseTotalMinutes(out int? total)
    {
        total = null;
        bool noHours = string.IsNullOrWhiteSpace(DocHours.Text), noMinutes = string.IsNullOrWhiteSpace(DocMinutes.Text);
        if (noHours && noMinutes) return true;

        int hours = 0, minutes = 0;
        if (!noHours && (!int.TryParse(DocHours.Text.Trim(), out hours) || hours < 0 || hours > 1_000_000))
            return Invalid(DocHours, "Numărul de ore trebuie să fie un număr întreg pozitiv.");
        if (!noMinutes && (!int.TryParse(DocMinutes.Text.Trim(), out minutes) || minutes < 0 || minutes > 59))
            return Invalid(DocMinutes, "Minutele trebuie să fie între 0 și 59.");

        total = hours * 60 + minutes;
        return true;
    }

    private bool Invalid(TextBox tb, string message)
    {
        MessageBox.Show(this, message, "Valoare invalidă", MessageBoxButton.OK, MessageBoxImage.Warning);
        tb.Focus();
        tb.SelectAll();
        return false;
    }

    private void SetStatus(string text) => StatusText.Text = $"{DateTime.Now:HH:mm:ss}  {text}";
}
