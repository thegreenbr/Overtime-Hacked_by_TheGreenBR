using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Overtime;

internal sealed class TrayMenu : SilverMenu
{
	private enum RowKind
	{
		Brand,
		Divider,
		Status,
		Active,
		Open,
		Toggle,
		Switch,
		Profile,
		Exit
	}

	private sealed class Row(RowKind kind, int height) : ToolStripMenuItem
	{
		public string Build = "";

		public bool Expanded;

		public bool First;

		public bool Last;

		public RowKind Kind => kind;

		public override bool CanSelect
		{
			get
			{
				RowKind rowKind = Kind;
				if ((uint)(rowKind - 4) <= 4u)
				{
					return true;
				}
				return false;
			}
		}

		protected override bool DismissWhenClicked
		{
			get
			{
				if (Kind != RowKind.Switch)
				{
					return CanSelect;
				}
				return false;
			}
		}

		public override Size GetPreferredSize(Size proposedSize)
		{
			double num = (double)(0.63f * (float)(Owner?.DeviceDpi ?? 96)) / 96.0;
			return new Size((int)Math.Round(284.0 * num), (int)Math.Round((double)height * num));
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics g = e.Graphics;
			GraphicsState gstate = g.Save();
			try
			{
				float num = 0.63f * (float)(Owner?.DeviceDpi ?? 96) / 96f;
				g.ScaleTransform(num, num);
				g.SmoothingMode = SmoothingMode.AntiAlias;
				float num2 = (float)Width / num;
				float num3 = (float)Height / num;
				Color color = Color.FromArgb(231, 231, 231);
				Color color2 = Color.FromArgb(194, 194, 194);
				StringFormat textFormat = new StringFormat(StringFormat.GenericTypographic)
				{
					LineAlignment = StringAlignment.Center,
					Trimming = StringTrimming.EllipsisCharacter,
					FormatFlags = StringFormatFlags.NoWrap
				};
				try
				{
					float num4 = num2 - 13f;
					using Pen pen = new Pen(Color.FromArgb(53, 53, 53));
					switch (Kind)
					{
					case RowKind.Brand:
					{
						using (SolidBrush brush2 = new SolidBrush(color2))
						{
							g.FillPolygon(brush2, new PointF[8]
							{
								new PointF(28f, 19f),
								new PointF(32f, 29f),
								new PointF(43f, 34f),
								new PointF(32f, 38f),
								new PointF(28f, 49f),
								new PointF(24f, 38f),
								new PointF(13f, 34f),
								new PointF(24f, 30f)
							});
						}
						TextAt("overtime.", 52f, 14f, num4 - 52f, 24f, 18f, color, bold: true);
						TextAt(Build, 52f, 38f, num4 - 52f, 19f, 13f, color2);
						return;
					}
					case RowKind.Divider:
						g.DrawLine(pen, 13f, num3 / 2f, num4, num3 / 2f);
						return;
					case RowKind.Status:
					{
						using (SolidBrush brush = new SolidBrush(ForeColor))
						{
							g.FillEllipse(brush, 13f, num3 / 2f - 3.5f, 7f, 7f);
						}
						TextAt(Text ?? "", 27f, 0f, num4 - 27f, num3, 14f, ForeColor);
						return;
					}
					case RowKind.Active:
						TextAt(Text ?? "", 13f, 0f, num4 - 13f, num3, 13f, color2);
						return;
					case RowKind.Profile:
					{
						using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(26, 26, 26)))
						{
							Panel(13f, 0f, num4 - 13f, num3, solidBrush.Color);
							if (!First)
							{
								g.FillRectangle(solidBrush, 13f, 0f, num4 - 13f, 9f);
							}
							if (!Last)
							{
								g.FillRectangle(solidBrush, 13f, num3 - 9f, num4 - 13f, 9f);
							}
						}
						if (Checked || Selected)
						{
							Panel(17f, 1f, num4 - 21f, num3 - 2f, Color.FromArgb(Selected ? 59 : 48, Selected ? 59 : 48, Selected ? 59 : 48));
						}
						TextAt(Text ?? "", 24f, 0f, num4 - 65f, num3, 14f, color);
						if (Checked)
						{
							TextAt("✓", num4 - 25f, 0f, 20f, num3, 14f, color);
						}
						return;
					}
					}
					if (Selected || (Kind == RowKind.Switch && Expanded))
					{
						Panel(13f, 3f, num4 - 13f, num3 - 6f, Color.FromArgb(37, 37, 37));
					}
					Color color3 = ((Kind == RowKind.Exit) ? Color.FromArgb(243, 111, 111) : color);
					string s = Kind switch
					{
						RowKind.Open => "\ue8a7", 
						RowKind.Toggle => "\ue7e8", 
						RowKind.Switch => "\ue81e", 
						_ => "\ue8ac", 
					};
					using Font font = new Font("Segoe MDL2 Assets", 12f, GraphicsUnit.Pixel);
					using SolidBrush brush3 = new SolidBrush(Enabled ? color3 : Color.Gray);
					g.DrawString(s, font, brush3, new RectangleF(22f, 0f, 18f, num3), textFormat);
					TextAt(Text ?? "", 39f, 0f, num4 - 65f, num3, 15f, color3);
					if (Kind == RowKind.Switch)
					{
						using (Pen pen2 = new Pen(color3))
						{
							float num5 = num4 - 16f;
							float num6 = num3 / 2f;
							g.DrawLines(pen2, (!Expanded) ? new PointF[3]
							{
								new PointF(num5 - 2f, num6 - 4f),
								new PointF(num5 + 2f, num6),
								new PointF(num5 - 2f, num6 + 4f)
							} : new PointF[3]
							{
								new PointF(num5 - 4f, num6 - 2f),
								new PointF(num5, num6 + 2f),
								new PointF(num5 + 4f, num6 - 2f)
							});
							return;
						}
					}
				}
				finally
				{
					if (textFormat != null)
					{
						((IDisposable)textFormat).Dispose();
					}
				}
				void TextAt(string value, float x, float y, float extent, float line, float px, Color color4, bool bold = false)
				{
					using Font font2 = new Font("Segoe UI", px * 1.18f, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
					using SolidBrush brush4 = new SolidBrush(Enabled ? color4 : Color.Gray);
					g.DrawString(value, font2, brush4, new RectangleF(x, y, Math.Max(1f, extent), line), textFormat);
				}
			}
			finally
			{
				g.Restore(gstate);
			}
			void Panel(float x, float y, float w, float ph, Color color4)
			{
				using SolidBrush brush4 = new SolidBrush(color4);
				g.FillRoundedRectangle(brush4, new RectangleF(x, y, w, ph), new SizeF(8f, 8f));
			}
		}
	}

	private const float LayoutScale = 0.63f;

	private const int ReferenceWidth = 284;

	private readonly Row status = new Row(RowKind.Status, 28);

	private readonly Row activeProfile = new Row(RowKind.Active, 28);

	private readonly Row open = new Row(RowKind.Open, 49)
	{
		Text = "Open Overtime"
	};

	private readonly Row toggle = new Row(RowKind.Toggle, 49);

	private readonly Row switchProfile = new Row(RowKind.Switch, 49)
	{
		Text = "Switch Profile",
		Expanded = true
	};

	private readonly Row exit = new Row(RowKind.Exit, 57)
	{
		Text = "Exit Overtime"
	};

	private readonly List<Row> choices = new List<Row>();

	private readonly Action<Profile> select;

	internal TrayMenu(string build, Action refresh, Action restore, Action toggleEngine, Action<Profile> selectProfile, Action close)
	{
		TrayMenu trayMenu = this;
		select = selectProfile;
		Padding = new Padding(0, 5, 0, 3);
		Items.AddRange(new Row(RowKind.Brand, 62)
		{
			Text = "overtime. " + build,
			Build = build
		}, new Row(RowKind.Divider, 23), status, activeProfile, new Row(RowKind.Divider, 21), open, toggle, switchProfile, new Row(RowKind.Divider, 28), exit);
		open.Click += (object? _, EventArgs _) =>
		{
			restore();
		};
		toggle.Click += (object? _, EventArgs _) =>
		{
			toggleEngine();
		};
		exit.Click += (object? _, EventArgs _) =>
		{
			close();
		};
		switchProfile.Click += (object? _, EventArgs _) =>
		{
			trayMenu.Expand(!trayMenu.switchProfile.Expanded);
		};
		Opening += (object? _, CancelEventArgs _) =>
		{
			refresh();
		};
	}

	public override Size GetPreferredSize(Size proposedSize)
	{
		Size preferredSize = base.GetPreferredSize(proposedSize);
		return new Size(LogicalToDeviceUnits((int)Math.Round(178.9199981689453)), preferredSize.Height);
	}

	protected override void OnItemClicked(ToolStripItemClickedEventArgs e)
	{
		if (e.ClickedItem != switchProfile)
		{
			base.OnItemClicked(e);
		}
	}

	private void Expand(bool expanded)
	{
		SuspendLayout();
		switchProfile.Expanded = expanded;
		foreach (Row choice in choices)
		{
			choice.Available = expanded;
		}
		ResumeLayout(performLayout: true);
		switchProfile.Invalidate();
		if (Visible)
		{
			FitToWorkArea();
		}
	}

	protected override bool ProcessCmdKey(ref Message m, Keys keyData)
	{
		if (keyData == Keys.Right && switchProfile.Selected && choices.Count > 0)
		{
			Expand(expanded: true);
			(choices.Find((Row r) => r.Checked) ?? choices[0]).Select();
			return true;
		}
		if (keyData == Keys.Left && (switchProfile.Selected || choices.Exists((Row r) => r.Selected)))
		{
			switchProfile.Select();
			Expand(expanded: false);
			return true;
		}
		return base.ProcessCmdKey(ref m, keyData);
	}

	internal void RefreshState(IReadOnlyList<Profile> profiles, Profile active, bool running, bool canToggle, bool commandsAllowed)
	{
		status.Text = (running ? "Engine active" : "Engine offline");
		status.ForeColor = (running ? Color.FromArgb(130, 207, 167) : Color.Silver);
		activeProfile.Text = "ACTIVE PROFILE / " + active.Name.ToUpperInvariant();
		activeProfile.ToolTipText = active.Name;
		toggle.Text = (running ? "Disable engine" : "Enable engine");
		Row row = open;
		Row row2 = switchProfile;
		bool flag = (exit.Enabled = commandsAllowed);
		bool enabled = (row2.Enabled = flag);
		row.Enabled = enabled;
		toggle.Enabled = canToggle & commandsAllowed;
		if (!choices.Select((Row row4) => row4.Tag).SequenceEqual(profiles))
		{
			SuspendLayout();
			foreach (Row choice in choices)
			{
				choice.Dispose();
			}
			choices.Clear();
			int num = Items.IndexOf(switchProfile) + 1;
			foreach (Profile profile in profiles)
			{
				Row row3 = new Row(RowKind.Profile, 43)
				{
					Tag = profile,
					Available = switchProfile.Expanded
				};
				row3.Click += (object? _, EventArgs _) =>
				{
					select(profile);
				};
				choices.Add(row3);
				Items.Insert(num++, row3);
			}
			if (choices.Count > 0)
			{
				choices[0].First = true;
				List<Row> list = choices;
				list[list.Count - 1].Last = true;
			}
			ResumeLayout(performLayout: true);
		}
		foreach (Row choice2 in choices)
		{
			Profile profile2 = (Profile)choice2.Tag;
			string text = (choice2.ToolTipText = profile2.Name);
			string text2 = (choice2.AccessibleName = text);
			choice2.Text = text2;
			choice2.Checked = profile2 == active;
			choice2.Enabled = commandsAllowed;
		}
	}
}
