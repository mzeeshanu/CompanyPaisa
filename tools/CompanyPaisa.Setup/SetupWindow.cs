using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CompanyPaisa.Setup;

/// <summary>One window: the questions, a button, and what is happening.</summary>
internal sealed class SetupWindow : Form
{
    private readonly Worker _worker;
    private readonly bool _uninstall;
    private readonly Action<string> _log;
    private readonly TextBox _code = new() { Multiline = true, Height = 64, ScrollBars = ScrollBars.Vertical };
    private readonly TextBox _email = new(), _folder = new(), _accessId = new(), _accessSecret = new() { UseSystemPasswordChar = true };
    private readonly TextBox _progress = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Height = 130, Dock = DockStyle.Fill, BackColor = SystemColors.Window };
    private readonly CheckBox _deleteData = new() { AutoSize = true }, _oldAgent = new() { AutoSize = true, Text = "Remove the old agent that starts when you sign in" };
    private readonly Button _go = new() { AutoSize = true, MinimumSize = new Size(110, 30) }, _close = new() { Text = "Close", AutoSize = true, MinimumSize = new Size(90, 30) };
    private readonly Button _remove = new() { Text = "Remove…", AutoSize = true, MinimumSize = new Size(90, 30) };
    private readonly TableLayoutPanel _rows = new() { ColumnCount = 1, AutoSize = true, Padding = new Padding(20), Dock = DockStyle.Fill };
    private bool _busy;

    public bool Done { get; private set; }
    /// <summary>Closed to remove the worker instead of updating it.</summary>
    public bool WantsRemoval { get; private set; }
    private readonly bool _mustReplace;

    public SetupWindow(Worker worker, bool uninstall, Action<string> log)
    {
        (_worker, _uninstall, _log) = (worker, uninstall, log);
        var installed = worker.InstalledVersion;
        var update = installed is not null;

        Text = "CompanyPaisa Worker";
        Font = new Font("Segoe UI", 9.75f);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = SystemColors.Window;
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520));

        Add(new Label { Text = uninstall ? "Remove the worker" : update ? "Update the worker" : "Install the worker", Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Margin = new Padding(0, 0, 0, 4) });
        if (uninstall)
        {
            Note("This stops the worker and removes it from this PC. The website and its data aren't touched.");
            _deleteData.Text = "Also delete its downloads and run history" + (worker.DataFolder is { } d ? $" ({d})" : "");
            Add(_deleteData);
        }
        else
        {
            Note(update
                ? $"Version {installed} is installed; this is {Worker.Version}. Its settings stay as they are. Fill in only what should change."
                : "It gathers CompanyPaisa's data on this PC and sends it to the site, also when nobody is signed in.");
            Field("Connection code", _code, "From the ops console, where this PC gets its key. It is a secret, so don't share it.");
            Field("Contact email", _email, "Sent to sec.gov only. The SEC wants to know who is downloading.");
            Folder();
            if (!update) _folder.Text = DefaultFolder();
            var advanced = new LinkLabel { Text = "The code has no Cloudflare token", AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            var token = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Visible = false, Margin = Padding.Empty };
            token.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520));
            advanced.LinkClicked += (_, _) => { token.Visible = true; advanced.Visible = false; };
            Add(advanced);
            Field("Cloudflare client ID", _accessId, null, token);
            Field("Cloudflare client secret", _accessSecret, null, token);
            Add(token);
            if (worker.OldAgent())
            {
                _mustReplace = !update;
                _oldAgent.Margin = new Padding(0, 14, 0, 0);
                Add(_oldAgent);
                Note("A PC can have only one. It is put back if the worker doesn't start. Its settings and run history stay.");
            }
        }

        _progress.Visible = false;
        Add(_progress);
        _go.Text = uninstall ? "Remove" : update ? "Update" : "Install";
        _go.Click += async (_, _) => await GoAsync();
        _close.Click += (_, _) => Close();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 14, 0, 0) };
        buttons.Controls.Add(_close);
        buttons.Controls.Add(_go);
        if (update && !uninstall)
        {
            _remove.Click += (_, _) => { WantsRemoval = true; Close(); };
            buttons.Controls.Add(_remove);
        }
        Add(buttons);
        Controls.Add(_rows);
        AcceptButton = _go;
        if (!uninstall && !Worker.HasPayload) { _go.Enabled = false; Say("This setup holds no version to install. Download the whole one from the ops console."); }
        FormClosing += (_, e) => e.Cancel = _busy;   // halfway is the one place not to stop
    }

    private async Task GoAsync()
    {
        if (_mustReplace && !_oldAgent.Checked) { Say("Tick \"" + _oldAgent.Text + "\" first."); return; }
        _busy = true;
        SetEnabled(false);
        _progress.Clear();
        var answers = new Dictionary<string, string>
        {
            ["connectionCode"] = _code.Text, ["contactEmail"] = _email.Text, ["dataFolder"] = _folder.Text,
            ["accessClientId"] = _accessId.Text, ["accessClientSecret"] = _accessSecret.Text,
            ["replaceOldAgent"] = _oldAgent.Checked ? "true" : "false"
        };
        var deleteData = _deleteData.Checked;
        try { Done = await Task.Run(() => _uninstall ? _worker.Uninstall(deleteData, Say) : _worker.Install(answers, Say)) == 0; }
        catch (Exception ex) { Say(ex.Message); }
        _busy = false;
        if (Done) { _go.Visible = _remove.Visible = false; _close.Enabled = true; _close.Focus(); }
        else SetEnabled(true);
    }

    private void SetEnabled(bool on)
    {
        foreach (var box in new Control[] { _code, _email, _folder, _accessId, _accessSecret, _deleteData, _oldAgent, _go, _remove, _close }) box.Enabled = on;
    }

    private void Say(string line)
    {
        if (InvokeRequired) { Invoke(new Action<string>(Say), line); return; }
        _progress.Visible = true;
        _progress.AppendText(line + Environment.NewLine);
        _log(line);
    }

    private void Add(Control control) => _rows.Controls.Add(control);

    private void Note(string text) => Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(520, 0), Margin = new Padding(0, 0, 0, 8) });

    private void Field(string title, Control box, string? help, TableLayoutPanel? rows = null)
    {
        rows ??= _rows;
        box.Dock = DockStyle.Fill;
        box.AccessibleName = title;
        rows.Controls.Add(new Label { Text = title, AutoSize = true, Margin = new Padding(0, 8, 0, 2), Font = new Font("Segoe UI Semibold", 9.75f) });
        rows.Controls.Add(box);
        if (help is not null) rows.Controls.Add(new Label { Text = help, AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(0, 2, 0, 0) });
    }

    private void Folder()
    {
        var row = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = Padding.Empty };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var browse = new Button { Text = "Browse…", AutoSize = true };
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Where the worker keeps its downloads", SelectedPath = _folder.Text };
            if (dialog.ShowDialog(this) == DialogResult.OK) _folder.Text = dialog.SelectedPath;
        };
        _folder.Dock = DockStyle.Fill;
        row.Controls.Add(_folder, 0, 0);
        row.Controls.Add(browse, 1, 0);
        Field("Data folder", row, "Grows to about 24 GB. Not inside OneDrive.");
        _folder.AccessibleName = "Data folder";
    }

    /// <summary>On the disk with the most room.</summary>
    private static string DefaultFolder()
    {
        DriveInfo? best = null;
        foreach (var drive in DriveInfo.GetDrives())
            if (drive.DriveType == DriveType.Fixed && drive.IsReady && (best is null || drive.AvailableFreeSpace > best.AvailableFreeSpace)) best = drive;
        return Path.Combine(best?.Name ?? @"C:\", "CompanyPaisa-worker");
    }
}
