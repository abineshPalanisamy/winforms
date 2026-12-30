// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Drawing;

namespace System.Windows.Forms.Tests;

public class ToolStripPanelRowControlCollectionTests
{
    [WinFormsFact]
    public void GetControl_ShouldNotThrowIndexOutOfRangeException()
    {
        // https://github.com/dotnet/winforms/issues/9126
        using Form form = new();
        using ToolStripContainer toolStripContainer = new();
        using ToolStrip toolStrip1 = new();
        using ToolStrip toolStrip2 = new();

        toolStripContainer.TopToolStripPanel.SuspendLayout();
        toolStripContainer.SuspendLayout();
        form.SuspendLayout();

        toolStripContainer.TopToolStripPanel.Controls.Add(toolStrip1);
        toolStripContainer.TopToolStripPanel.Controls.Add(toolStrip2);

        toolStrip1.Location = new Point(3, 0);
        toolStrip2.Location = new Point(148, 0);

        form.Controls.Add(toolStripContainer);
        toolStripContainer.TopToolStripPanel.ResumeLayout(false);
        toolStripContainer.TopToolStripPanel.PerformLayout();
        toolStripContainer.ResumeLayout(false);
        toolStripContainer.PerformLayout();
        form.ResumeLayout(false);

        var exception = Record.Exception(form.Show);

        Assert.Null(exception);
    }

    [WinFormsTheory]
    [InlineData(145)]
    [InlineData(181)]
    [InlineData(218)]
    [InlineData(290)]
    public void JoinRow_OverlappingLocation_PreservesOrder(int firstStripWidth)
    {
        using ToolStripPanel panel = new() { Size = new Size(1000, 100) };
        using ToolStrip toolStrip1 = new() { AutoSize = false, Size = new Size(firstStripWidth, 25) };
        using ToolStrip toolStrip2 = new() { AutoSize = false, Size = new Size(100, 25) };

        panel.SuspendLayout();
        panel.Controls.Add(toolStrip1);
        panel.Controls.Add(toolStrip2);

        // Model the first strip growing at 125%, 150%, and 200% past the next strip's design location.
        toolStrip1.Location = new Point(3, 0);
        toolStrip2.Location = new Point(148, 0);
        panel.ResumeLayout(true);

        ToolStripPanelRow row = Assert.Single(panel.Rows);
        Assert.Equal<Control>([toolStrip1, toolStrip2], row.Controls);
        Assert.True(toolStrip1.Right <= toolStrip2.Left);
        Assert.Equal(toolStrip1.Top, toolStrip2.Top);
    }

    [WinFormsTheory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(199, true)]
    [InlineData(200, false)]
    [InlineData(201, false)]
    public void JoinRow_Dragging_InsertsAtDropLocation(int xOffset, bool insertBefore)
    {
        using ToolStripPanel panel = new() { Size = new Size(1000, 100) };
        using ToolStrip toolStrip1 = new() { AutoSize = false, Size = new Size(200, 25) };
        using ToolStrip toolStrip2 = new() { AutoSize = false, Size = new Size(100, 25) };
        panel.Join(toolStrip1, new Point(3, 0));
        Point dropLocation = new(toolStrip1.Left + xOffset, toolStrip1.Top);

        ISupportToolStripPanel draggedControl = toolStrip2;
        draggedControl.BeginDrag();
        try
        {
            panel.Join(toolStrip2, dropLocation);
        }
        finally
        {
            draggedControl.EndDrag();
        }

        ToolStripPanelRow row = Assert.Single(panel.Rows);
        Control[] expected = insertBefore ? [toolStrip2, toolStrip1] : [toolStrip1, toolStrip2];
        Assert.Equal(expected, row.Controls);
        Assert.False(toolStrip1.Bounds.IntersectsWith(toolStrip2.Bounds));
    }
}
