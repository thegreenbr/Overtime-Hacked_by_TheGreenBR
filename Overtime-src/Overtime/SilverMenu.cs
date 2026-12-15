using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Overtime;

internal class SilverMenu : ContextMenuStrip
{
	private sealed class SilverRenderer : ToolStripProfessionalRenderer
	{
		public SilverRenderer()
		{
			RoundedEdges = false;
		}

		protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
		{
			e.Graphics.Clear(e.ToolStrip.BackColor);
		}

		protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
		{
			Size clientSize = e.ToolStrip.ClientSize;
			int num = e.ToolStrip.LogicalToDeviceUnits(8);
			using Pen pen = new Pen(Color.FromArgb(55, 55, 55));
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			e.Graphics.DrawRoundedRectangle(pen, new Rectangle(0, 0, clientSize.Width - 1, clientSize.Height - 1), new Size(num, num));
		}
	}

	private readonly Timer fade = new Timer
	{
		Interval = 15
	};

	private readonly Stopwatch elapsed = new Stopwatch();

	private Rectangle workArea;

	internal SilverMenu()
	{
		BackColor = Color.FromArgb(16, 16, 16);
		ForeColor = Color.FromArgb(229, 229, 232);
		Renderer = new SilverRenderer();
		ShowImageMargin = false;
		fade.Tick += (object? _, EventArgs _) =>
		{
			double num = Math.Min(1.0, elapsed.Elapsed.TotalMilliseconds / 120.0);
			Opacity = 1.0 - 0.35 * Math.Pow(1.0 - num, 2.0);
			if (num >= 1.0)
			{
				fade.Stop();
			}
		};
	}

	protected override void OnOpening(CancelEventArgs e)
	{
		workArea = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
		base.OnOpening(e);
		if (!e.Cancel)
		{
			Opacity = (SystemInformation.IsMenuAnimationEnabled ? 0.65 : 1.0);
		}
	}

	protected override void OnOpened(EventArgs e)
	{
		FitToWorkArea();
		base.OnOpened(e);
		BeginInvoke(() =>
		{
			if (Visible)
			{
				FitToWorkArea();
			}
		});
		if (Opacity < 1.0)
		{
			elapsed.Restart();
			fade.Start();
		}
	}

	protected void FitToWorkArea()
	{
		Rectangle rectangle = workArea;
		Location = new Point(Math.Clamp(Left, rectangle.Left, Math.Max(rectangle.Left, rectangle.Right - Width)), Math.Clamp(Top, rectangle.Top, Math.Max(rectangle.Top, rectangle.Bottom - Height)));
	}

	protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
	{
		fade.Stop();
		base.OnClosed(e);
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		if (Width < 2 || Height < 2)
		{
			return;
		}
		using GraphicsPath graphicsPath = new GraphicsPath();
		int num = Math.Clamp(LogicalToDeviceUnits(16), 1, Math.Min(Width, Height));
		graphicsPath.AddRoundedRectangle(ClientRectangle, new Size(num / 2, num / 2));
		Region = new Region(graphicsPath);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			fade.Dispose();
		}
		base.Dispose(disposing);
	}
}
