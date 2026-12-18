#nullable enable
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Windows.Forms;

namespace AblPaint;

public partial class SuggestPathDialog : Form
{
    public DirectoryInfo? SelectedPath { get; private set; }
    public PathSelectionType SelectionType { get; private set; }

    public SuggestPathDialog()
    {
        InitializeComponent();
    }

    private void SuggestPathDialog_Load(object sender, EventArgs e)
    {
        SelectedPath = null;
        SelectionType = PathSelectionType.None;
        listView1.Columns.Clear();
        listView1.Columns.Add("Program name");
        listView1.Columns.Add("Path");
        listView1.Columns[0].Width = 100;
        listView1.Columns[1].Width = 590;
        listView1.ListViewItemSorter = new ListViewColumnSorter();
    }

    private void SuggestPathDialog_Shown(object sender, EventArgs e)
    {
        try
        {
            var path = GetUserProgramsRootPath();

            if (!path.Exists)
                return;

            var files = path.GetFiles().OrderBy(f => f.Name).ToList();

            foreach (var fileInfo in files)
            {
                if (fileInfo.Extension.ToLower() != ".bas")
                    continue;

                var name = fileInfo.Name.ToUpper().Substring(0, fileInfo.Name.Length - 4);
                var item = new ListViewItem(name);
                var dir = new DirectoryInfo(fileInfo.FullName.Substring(0, fileInfo.FullName.Length - 4));
                item.SubItems.Add(dir.FullName);

                try
                {
                    if (!dir.Exists)
                        dir.Create();
                }
                catch
                {
                    // Ignored
                }

                listView1.Items.Add(item);
                item.Tag = dir;
            }
        }
        catch (Exception exception)
        {
            btnOk.Enabled = false;
            MessageBox.Show(this, exception.Message, @"Failed to load ABL program paths", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        btnOk.Enabled = listView1.Items.Count > 0;
        var sorter = (ListViewColumnSorter)listView1.ListViewItemSorter;
        sorter.SortColumn = 0;
        sorter.Order = SortOrder.Ascending;
    }

    private static DirectoryInfo GetUserProgramsRootPath()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programsRoot = Path.Combine(folder, "AblPrograms");

        if (!Directory.Exists(programsRoot))
            Directory.CreateDirectory(programsRoot);

        var userPrograms = Path.Combine(programsRoot, "UserPrograms");

        if (!Directory.Exists(userPrograms))
            Directory.CreateDirectory(userPrograms);

        return new DirectoryInfo(userPrograms);
    }

    private void listView1_ColumnClick(object sender, ColumnClickEventArgs e)
    {
        var sorter = (ListViewColumnSorter)listView1.ListViewItemSorter;
        
        if (e.Column == sorter.SortColumn)
        {
            sorter.Order = sorter.Order == SortOrder.Ascending ? SortOrder.Descending : SortOrder.Ascending;
        }
        else
        {
            sorter.SortColumn = e.Column;
            sorter.Order = SortOrder.Ascending;
        }

        listView1.Sort();
    }

    private void btnOther_Click(object sender, EventArgs e)
    {
        SelectedPath = null;
        SelectionType = PathSelectionType.None;
        DialogResult = DialogResult.OK;
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (listView1.SelectedItems.Count <= 0)
        {
            MessageBox.Show(this, @"Please select a program path.", @"No Path Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SelectedPath = listView1.SelectedItems[0].Tag as DirectoryInfo;

        if (SelectedPath == null)
            throw new SystemException("This is not good.");

        SelectionType = PathSelectionType.Selected;
        DialogResult = DialogResult.OK;
    }

    private void listView1_MouseDoubleClick(object sender, MouseEventArgs e)
    {
        var li = listView1.GetItemAt(e.X, e.Y);

        if (li == null)
            return;

        li.Selected = true;
        btnOk_Click(sender, EventArgs.Empty);
    }
}

file class ListViewColumnSorter : IComparer
{
    private readonly CaseInsensitiveComparer _objectCompare;
    public int SortColumn { set; get; }
    public SortOrder Order { set; get; }

    public ListViewColumnSorter()
    {
        SortColumn = 0;
        Order = SortOrder.None;
        _objectCompare = new CaseInsensitiveComparer();
    }

    public int Compare(object? x, object? y)
    {
        var listviewX = (ListViewItem?)x;
        var listviewY = (ListViewItem?)y;

        if (listviewX == null && listviewY == null)
            return 0;

        if (listviewX == null)
            return Order == SortOrder.Ascending ? -1 : 1;

        if (listviewY == null)
            return Order == SortOrder.Ascending ? 1 : -1;

        var compareResult = _objectCompare.Compare(listviewX.SubItems[SortColumn].Text, listviewY.SubItems[SortColumn].Text);

        return Order switch
        {
            SortOrder.Ascending => compareResult,
            SortOrder.Descending => (-compareResult),
            _ => 0
        };
    }
}

public enum PathSelectionType
{
    None,
    Selected,
    Cancelled
}
