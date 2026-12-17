using System;
using System.IO;
using System.Windows.Forms;

namespace AblPaint;

public partial class SuggestPathDialog : Form
{
    public SuggestPathDialog()
    {
        InitializeComponent();
    }

    private void SuggestPathDialog_Load(object sender, EventArgs e)
    {
        listView1.Columns.Clear();
        listView1.Columns.Add("Program name");
        listView1.Columns.Add("Path");
        listView1.Columns[0].Width = 100;
        listView1.Columns[1].Width = 590;
    }

    private void SuggestPathDialog_Shown(object sender, EventArgs e)
    {
        try
        {
            var path = GetUserProgramsRootPath();

            if (!path.Exists)
                return;

            var files = path.GetFiles();

            foreach (var fileInfo in files)
            {
                if (fileInfo.Extension.ToLower() != ".abl")
                    continue;

                var item = new ListViewItem(fileInfo.Name);
                item.SubItems.Add(fileInfo.FullName);
                listView1.Items.Add(item);
            }
        }
        catch (Exception exception)
        {
            btnOk.Enabled = false;
            MessageBox.Show(this, exception.Message, @"Failed to load ABL program paths", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        btnOk.Enabled = listView1.Items.Count > 0;
    }

    private static DirectoryInfo GetUserProgramsRootPath()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programsRoot = Path.Combine(folder, "AblPrograms");

        if (!Directory.Exists(programsRoot))
            Directory.CreateDirectory(programsRoot);

        return new DirectoryInfo(programsRoot);
    }
}
