using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;
using Overtime.Engine;

namespace Overtime;

public sealed class ProfileDialog : Window
{
	private sealed record Step(int Key, int Wait = 0)
	{
		public bool IsWait => Key == 0;
	}

	private sealed class Draft(Macro macro)
	{
		public Macro Macro = macro.Copy();

		public List<Step> Steps = Expand(macro);

		private static List<Step> Expand(Macro m)
		{
			List<Step> list = new List<Step>();
			for (int i = 0; i < m.Actions.Length; i++)
			{
				list.Add(new Step(m.Actions[i]));
				int num = m.WaitAfterAt(i);
				if (num > 0)
				{
					list.Add(new Step(0, num));
				}
			}
			return list;
		}
	}

	private sealed class KeyDialog : Window
	{
		private bool capturing;

		private readonly Button capture;

		private readonly TextBlock currentLabel;

		private readonly bool isBind;

		public int Value { get; private set; }

		public KeyDialog(int initial, bool isBind)
		{
			KeyDialog keyDialog = this;
			this.isBind = isBind;
			Value = initial;
			Title = (isBind ? "Set bind" : "Keyboard / mouse action");
			Width = 355.0;
			SizeToContent = SizeToContent.Height;
			WindowStartupLocation = WindowStartupLocation.CenterOwner;
			Background = Color("#151515");
			Foreground = Color("#F3F3F3");
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(18.0)
			};
			Chrome(this, stackPanel, resizable: false);
			stackPanel.Children.Add(Label("SELECT KEY"));
			currentLabel = new TextBlock
			{
				Text = ((Value == 0) ? "No key selected" : InputEngine.KeyName(Value)),
				FontSize = 17.0,
				FontWeight = FontWeights.SemiBold,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 10.0, 0.0, 10.0)
			};
			stackPanel.Children.Add(Panel(currentLabel));
			capture = new Button
			{
				Content = "Set key",
				MinHeight = 32.0
			};
			capture.Click += (object _, RoutedEventArgs _) =>
			{
				keyDialog.capturing = true;
				keyDialog.capture.Content = "Press a key or mouse button…";
			};
			capture.Margin = new Thickness(0.0, 12.0, 0.0, 6.0);
			stackPanel.Children.Add(capture);
			stackPanel.Children.Add(Label("Esc cancels capture."));
			WrapPanel wrapPanel = new WrapPanel
			{
				HorizontalAlignment = HorizontalAlignment.Right,
				Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
			};
			if (isBind)
			{
				wrapPanel.Children.Add(Btn("Clear", () =>
				{
					keyDialog.Choose(0);
				}));
			}
			wrapPanel.Children.Add(Btn("Cancel", () =>
			{
				keyDialog.DialogResult = false;
			}));
			wrapPanel.Children.Add(Btn("Save", () =>
			{
				if (!keyDialog.capturing && ((keyDialog.Value != 0) | isBind))
				{
					keyDialog.DialogResult = true;
				}
			}));
			stackPanel.Children.Add(wrapPanel);
			PreviewKeyDown += (object _, KeyEventArgs e) =>
			{
				//IL_0016: Unknown result type (might be due to invalid IL or missing references)
				//IL_0020: Invalid comparison between Unknown and I4
				//IL_002b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0023: Unknown result type (might be due to invalid IL or missing references)
				//IL_0030: Unknown result type (might be due to invalid IL or missing references)
				//IL_0031: Unknown result type (might be due to invalid IL or missing references)
				//IL_0034: Invalid comparison between Unknown and I4
				//IL_0058: Unknown result type (might be due to invalid IL or missing references)
				if (keyDialog.capturing)
				{
					e.Handled = true;
					Key val = (((int)e.Key == 156) ? e.SystemKey : e.Key);
					if ((int)val == 13)
					{
						keyDialog.capturing = false;
						keyDialog.capture.Content = "Set key";
					}
					else
					{
						int k = KeyInterop.VirtualKeyFromKey(val);
						if (keyDialog.Allowed(k))
						{
							keyDialog.Choose(k);
						}
					}
				}
			};
			PreviewMouseDown += (object _, MouseButtonEventArgs e) =>
			{
				if (keyDialog.capturing)
				{
					e.Handled = true;
					int k = e.ChangedButton switch
					{
						MouseButton.Left => 1, 
						MouseButton.Right => 2, 
						MouseButton.Middle => 4, 
						MouseButton.XButton1 => 5, 
						MouseButton.XButton2 => 6, 
						_ => 0, 
					};
					if (keyDialog.Allowed(k))
					{
						keyDialog.Choose(k);
					}
				}
			};
		}

		private bool Allowed(int k)
		{
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Invalid comparison between Unknown and I4
			bool flag = k > 0 && k <= 254 && k != 117 && (!isBind || (k != 220 && k != 226));
			if (flag)
			{
				bool flag2 = (((uint)(k - 1) <= 1u || (uint)(k - 4) <= 2u) ? true : false);
				flag = flag2 || (int)KeyInterop.KeyFromVirtualKey(k) > 0;
			}
			return flag;
		}

		private void Choose(int k)
		{
			Value = k;
			capturing = false;
			capture.Content = "Set key";
			currentLabel.Text = ((k == 0) ? "No key selected" : InputEngine.KeyName(k));
		}
	}

	private readonly List<Draft> drafts;

	private readonly TextBox profileName;

	private readonly TextBox macroName;

	private readonly ListBox macroList;

	private readonly ListBox stepList;

	private readonly Button bind;

	private readonly Button repeat;

	private readonly Button hold;

	private readonly Button burst;

	private readonly Button addKey;

	private readonly Button addWait;

	private readonly Button editStep;

	private readonly Button deleteStep;

	private readonly Button duplicateStep;

	private readonly Button duplicateMacro;

	private readonly Button deleteMacro;

	private readonly TextBlock details;

	private readonly TextBlock status;

	private readonly Grid editor;

	private readonly CheckBox enabled;

	private Draft? current;

	private bool loading;

	private Point dragStart;

	private int dragIndex = -1;

	private bool dragging;

	public string ProfileName { get; private set; } = "";

	public List<Macro> Macros { get; private set; } = new List<Macro>();

	private static Brush Color(string hex)
	{
		return (Brush)new BrushConverter().ConvertFromString(hex);
	}

	private static TextBlock Label(string text, double size = 11.0)
	{
		TextBlock textBlock = new TextBlock();
		textBlock.Text = text;
		textBlock.FontSize = size;
		textBlock.Margin = new Thickness(0.0, 0.0, 0.0, 6.0);
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
		return textBlock;
	}

	private static Button Btn(string text, Action click, string? hint = null)
	{
		Button button = new Button();
		button.Content = text;
		button.Margin = new Thickness(0.0, 0.0, 6.0, 4.0);
		button.MinHeight = 30.0;
		button.ToolTip = hint;
		button.Click += (object _, RoutedEventArgs _) =>
		{
			click();
		};
		return button;
	}

	private static Border Panel(UIElement child)
	{
		Border border = new Border();
		border.CornerRadius = new CornerRadius(10.0);
		border.BorderThickness = new Thickness(1.0);
		border.Padding = new Thickness(12.0);
		border.Child = child;
		border.SetResourceReference(Border.BackgroundProperty, "Surface");
		border.SetResourceReference(Border.BorderBrushProperty, "Stroke");
		return border;
	}

	private static ListBox List()
	{
		ListBox listBox = new ListBox
		{
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Padding = new Thickness(0.0)
		};
		ScrollViewer.SetHorizontalScrollBarVisibility((DependencyObject)(object)listBox, ScrollBarVisibility.Disabled);
		Style style = new Style(typeof(ListBoxItem))
		{
			Setters = 
			{
				(SetterBase)new Setter(Control.ForegroundProperty, Color("#E5E5E5")),
				(SetterBase)new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch),
				(SetterBase)new Setter(Control.PaddingProperty, new Thickness(8.0, 7.0, 8.0, 7.0)),
				(SetterBase)new Setter(FrameworkElement.MarginProperty, new Thickness(0.0, 0.0, 0.0, 3.0))
			}
		};
		FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
		frameworkElementFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6.0));
		frameworkElementFactory.SetValue(Border.PaddingProperty, new Thickness(8.0, 7.0, 8.0, 7.0));
		frameworkElementFactory.SetResourceReference(Border.BackgroundProperty, "RowSurface");
		FrameworkElementFactory child = new FrameworkElementFactory(typeof(ContentPresenter));
		frameworkElementFactory.AppendChild(child);
		frameworkElementFactory.Name = "Row";
		ControlTemplate controlTemplate = new ControlTemplate(typeof(ListBoxItem))
		{
			VisualTree = frameworkElementFactory
		};
		Trigger trigger = new Trigger
		{
			Property = UIElement.IsMouseOverProperty,
			Value = true
		};
		trigger.Setters.Add(new Setter(Border.BackgroundProperty, Color("#303030"), "Row"));
		controlTemplate.Triggers.Add(trigger);
		Trigger trigger2 = new Trigger
		{
			Property = ListBoxItem.IsSelectedProperty,
			Value = true
		};
		trigger2.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentSoft"), "Row"));
		trigger2.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("Accent"), "Row"));
		trigger2.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1.0), "Row"));
		controlTemplate.Triggers.Add(trigger2);
		style.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate));
		listBox.ItemContainerStyle = style;
		return listBox;
	}

	private static void DockAdd(DockPanel p, UIElement e, Dock where)
	{
		DockPanel.SetDock(e, where);
		p.Children.Add(e);
	}

	private static void Fade(UIElement e)
	{
		e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.45, 1.0, TimeSpan.FromMilliseconds(240L))
		{
			EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			},
			FillBehavior = FillBehavior.Stop
		});
	}

	private static void Chrome(Window w, UIElement content, bool resizable)
	{
		w.WindowStyle = WindowStyle.None;
		w.ResizeMode = (resizable ? ResizeMode.CanResize : ResizeMode.NoResize);
		w.ShowInTaskbar = false;
		WindowChrome.SetWindowChrome(w, new WindowChrome
		{
			CaptionHeight = 0.0,
			ResizeBorderThickness = new Thickness(resizable ? 6 : 0),
			GlassFrameThickness = new Thickness(0.0),
			CornerRadius = new CornerRadius(10.0),
			UseAeroCaptionButtons = false
		});
		Border border = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			BorderThickness = new Thickness(1.0),
			Background = Color("#111111"),
			BorderBrush = Color("#353535")
		};
		DockPanel dockPanel = (DockPanel)(border.Child = new DockPanel());
		Grid header = new Grid
		{
			Height = 40.0,
			Background = Brushes.Transparent,
			Margin = new Thickness(12.0, 3.0, 8.0, 0.0)
		};
		header.ColumnDefinitions.Add(new ColumnDefinition());
		header.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		Path element = new Path
		{
			Data = Geometry.Parse("M12,0 L15,9 L24,12 L15,15 L12,24 L9,15 L0,12 L9,9 Z"),
			Fill = Color("#D0D0D0"),
			Width = 17.0,
			Height = 17.0,
			Stretch = Stretch.Uniform,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		stackPanel.Children.Add(element);
		stackPanel.Children.Add(new TextBlock
		{
			Text = w.Title,
			FontWeight = FontWeights.SemiBold,
			FontSize = 12.0
		});
		header.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		if (resizable)
		{
			Button button = Btn("□", () =>
			{
				w.WindowState = ((w.WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
			}, "Maximize / restore");
			button.Width = 32.0;
			stackPanel2.Children.Add(button);
		}
		Button button2 = Btn("×", () =>
		{
			w.Close();
		}, "Close");
		button2.Width = 32.0;
		button2.FontSize = 15.0;
		stackPanel2.Children.Add(button2);
		Grid.SetColumn(stackPanel2, 1);
		header.Children.Add(stackPanel2);
		stackPanel.Background = Brushes.Transparent;
		stackPanel.MouseLeftButtonDown += (object _, MouseButtonEventArgs e) =>
		{
			if ((e.ClickCount == 2) & resizable)
			{
				w.WindowState = ((w.WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
			}
			else if (e.LeftButton == MouseButtonState.Pressed && w.WindowState == WindowState.Normal)
			{
				w.DragMove();
			}
		};
		header.MouseLeftButtonDown += (object _, MouseButtonEventArgs e) =>
		{
			if (e.OriginalSource == header && e.LeftButton == MouseButtonState.Pressed && w.WindowState == WindowState.Normal)
			{
				w.DragMove();
			}
		};
		DockAdd(dockPanel, header, Dock.Top);
		DockAdd(dockPanel, new Border
		{
			Height = 1.0,
			Background = Color("#303030"),
			Margin = new Thickness(12.0, 0.0, 12.0, 0.0)
		}, Dock.Top);
		dockPanel.Children.Add(content);
		w.Content = border;
	}

	private int RowAt(DependencyObject? source)
	{
		if (source == null)
		{
			return -1;
		}
		if (ItemsControl.ContainerFromElement(stepList, source) is ListBoxItem container)
		{
			return stepList.ItemContainerGenerator.IndexFromContainer((DependencyObject)(object)container);
		}
		return -1;
	}

	private void SetupDrag()
	{
		stepList.AllowDrop = true;
		stepList.PreviewMouseLeftButtonDown += (object _, MouseButtonEventArgs e) =>
		{
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			object originalSource = e.OriginalSource;
			dragIndex = RowAt((DependencyObject?)((originalSource is DependencyObject) ? originalSource : null));
			dragStart = e.GetPosition(stepList);
		};
		stepList.PreviewMouseLeftButtonUp += (object _, MouseButtonEventArgs _) =>
		{
			dragIndex = -1;
		};
		stepList.PreviewMouseMove += (object _, MouseEventArgs e) =>
		{
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			if (!dragging && dragIndex >= 0 && current != null && e.LeftButton == MouseButtonState.Pressed)
			{
				Point position = e.GetPosition(stepList);
				if (!(Math.Abs(position.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance) || !(Math.Abs(position.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance))
				{
					int num = dragIndex;
					dragging = true;
					try
					{
						DragDrop.DoDragDrop((DependencyObject)(object)stepList, new DataObject("Overtime.EditorStep", num), DragDropEffects.Move);
					}
					finally
					{
						dragging = false;
						dragIndex = -1;
					}
				}
			}
		};
		stepList.DragOver += (object _, DragEventArgs e) =>
		{
			int effects;
			if (dragging && e.Data.GetDataPresent("Overtime.EditorStep"))
			{
				object originalSource = e.OriginalSource;
				if (RowAt((DependencyObject?)((originalSource is DependencyObject) ? originalSource : null)) >= 0)
				{
					effects = 2;
					goto IL_0033;
				}
			}
			effects = 0;
			goto IL_0033;
			IL_0033:
			e.Effects = (DragDropEffects)effects;
			e.Handled = true;
			if (e.Effects == DragDropEffects.Move)
			{
				object originalSource2 = e.OriginalSource;
				int num = RowAt((DependencyObject?)((originalSource2 is DependencyObject) ? originalSource2 : null));
				if (num >= 0)
				{
					stepList.SelectedIndex = num;
				}
			}
		};
		stepList.Drop += (object _, DragEventArgs e) =>
		{
			e.Handled = true;
			if (dragging && current != null && e.Data.GetData("Overtime.EditorStep") is int num)
			{
				object originalSource = e.OriginalSource;
				int num2 = RowAt((DependencyObject?)((originalSource is DependencyObject) ? originalSource : null));
				if (num >= 0 && num2 >= 0 && num < current.Steps.Count && num2 < current.Steps.Count && num != num2)
				{
					Step item = current.Steps[num];
					current.Steps.RemoveAt(num);
					current.Steps.Insert(num2, item);
					RefreshSteps(num2);
				}
			}
		};
		stepList.PreviewKeyDown += (object _, KeyEventArgs e) =>
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Invalid comparison between Unknown and I4
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Invalid comparison between Unknown and I4
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Invalid comparison between Unknown and I4
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Invalid comparison between Unknown and I4
			bool flag = (Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.None;
			if (flag)
			{
				Key key = e.Key;
				bool flag2 = (((int)key == 24 || (int)key == 26) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				Move(((int)e.Key != 24) ? 1 : (-1));
				e.Handled = true;
			}
		};
	}

	public ProfileDialog(string profile, List<Macro> macros, bool create)
	{
		Title = (create ? "overtime. — New profile" : "overtime. — Profile editor");
		Width = 860.0;
		Height = 660.0;
		MinWidth = 690.0;
		MinHeight = 520.0;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		FontFamily = new FontFamily("Segoe UI");
		Background = Color("#0C0C0C");
		Foreground = Color("#F3F3F3");
		drafts = macros.Select((Macro m) => new Draft(m)).ToList();
		DockPanel root = new DockPanel
		{
			Margin = new Thickness(18.0, 12.0, 18.0, 16.0)
		};
		Chrome(this, root, resizable: true);
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 14.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = "PROFILE EDITOR",
			FontSize = 23.0,
			FontWeight = FontWeights.Bold
		});
		stackPanel.Children.Add(Label("Overtime / Configure your actions"));
		stackPanel.Children.Add(Label("PROFILE NAME"));
		profileName = new TextBox
		{
			Text = (create ? "" : profile),
			IsReadOnly = !create,
			MaxLength = 35
		};
		stackPanel.Children.Add(profileName);
		DockAdd(root, stackPanel, Dock.Top);
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		stackPanel2.Children.Add(Btn("Cancel", () =>
		{
			DialogResult = false;
		}));
		Button button = Btn("Save profile", SaveProfile);
		button.SetResourceReference(Control.BorderBrushProperty, "Accent");
		stackPanel2.Children.Add(button);
		DockAdd(dockPanel, stackPanel2, Dock.Right);
		status = Label("Changes are saved only when you confirm.");
		status.TextWrapping = TextWrapping.Wrap;
		dockPanel.Children.Add(status);
		DockAdd(root, dockPanel, Dock.Bottom);
		Grid grid = new Grid
		{
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(220.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(12.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				}
			}
		};
		root.Children.Add(grid);
		DockPanel dockPanel2 = new DockPanel();
		DockAdd(dockPanel2, new StackPanel
		{
			Children = 
			{
				(UIElement)Label("01 / MACROS"),
				(UIElement)Btn("+ New macro", NewMacro)
			}
		}, Dock.Top);
		WrapPanel wrapPanel = new WrapPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		duplicateMacro = Btn("Duplicate", DuplicateMacro);
		deleteMacro = Btn("Delete", DeleteMacro);
		wrapPanel.Children.Add(duplicateMacro);
		wrapPanel.Children.Add(deleteMacro);
		DockAdd(dockPanel2, wrapPanel, Dock.Bottom);
		macroList = List();
		dockPanel2.Children.Add(macroList);
		grid.Children.Add(Panel(dockPanel2));
		DockPanel dockPanel3 = new DockPanel();
		StackPanel stackPanel3 = new StackPanel
		{
			Children = { (UIElement)Label("02 / TRIGGER SETTINGS") }
		};
		macroName = new TextBox
		{
			MaxLength = 70,
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		stackPanel3.Children.Add(macroName);
		DockPanel dockPanel4 = new DockPanel();
		enabled = new CheckBox
		{
			VerticalAlignment = VerticalAlignment.Center,
			ToolTip = "Enable macro"
		};
		DockAdd(dockPanel4, enabled, Dock.Right);
		TextBlock textBlock = Label("Active", 12.0);
		textBlock.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
		DockAdd(dockPanel4, textBlock, Dock.Right);
		bind = Btn("Set bind", SetBind);
		DockAdd(dockPanel4, bind, Dock.Right);
		dockPanel4.Children.Add(Label("Trigger / bind", 12.0));
		stackPanel3.Children.Add(dockPanel4);
		stackPanel3.Children.Add(Label("EXECUTION MODE"));
		WrapPanel wrapPanel2 = new WrapPanel();
		repeat = Btn("While holding", () =>
		{
			SetMode("repeat");
		});
		hold = Btn("Hold key", () =>
		{
			SetMode("hold");
		});
		burst = Btn("Once", () =>
		{
			SetMode("burst");
		});
		wrapPanel2.Children.Add(repeat);
		wrapPanel2.Children.Add(hold);
		wrapPanel2.Children.Add(burst);
		stackPanel3.Children.Add(wrapPanel2);
		details = Label("");
		details.TextWrapping = TextWrapping.Wrap;
		stackPanel3.Children.Add(details);
		DockAdd(dockPanel3, stackPanel3, Dock.Top);
		WrapPanel wrapPanel3 = new WrapPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 3.0)
		};
		addKey = Btn("+ Key", () =>
		{
			AddStep(wait: false);
		}, "Add keyboard or mouse tap");
		addWait = Btn("+ Wait", () =>
		{
			AddStep(wait: true);
		}, "Add ordinary sequence wait");
		editStep = Btn("Edit", EditStep);
		duplicateStep = Btn("Duplicate", DuplicateStep);
		deleteStep = Btn("Delete", DeleteStep);
		Button[] array = new Button[5] { addKey, addWait, editStep, duplicateStep, deleteStep };
		foreach (Button element in array)
		{
			wrapPanel3.Children.Add(element);
		}
		DockAdd(dockPanel3, wrapPanel3, Dock.Top);
		DockAdd(dockPanel3, Label("03 / ACTION SEQUENCE  ·  DRAG TO REORDER"), Dock.Top);
		stepList = List();
		SetupDrag();
		dockPanel3.Children.Add(stepList);
		editor = new Grid();
		editor.Children.Add(dockPanel3);
		Border element2 = Panel(editor);
		Grid.SetColumn(element2, 2);
		grid.Children.Add(element2);
		macroList.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			if (!loading)
			{
				Select(macroList.SelectedIndex);
			}
		};
		stepList.SelectionChanged += (object _, SelectionChangedEventArgs _) =>
		{
			UpdateButtons();
		};
		stepList.MouseDoubleClick += (object _, MouseButtonEventArgs _) =>
		{
			EditStep();
		};
		macroName.TextChanged += (object _, TextChangedEventArgs _) =>
		{
			if (!loading && current != null)
			{
				current.Macro.Name = macroName.Text;
				UpdateMacroTitle();
			}
		};
		enabled.Checked += (object _, RoutedEventArgs _) =>
		{
			if (!loading && current != null)
			{
				current.Macro.Enabled = true;
			}
		};
		enabled.Unchecked += (object _, RoutedEventArgs _) =>
		{
			if (!loading && current != null)
			{
				current.Macro.Enabled = false;
			}
		};
		RefreshMacros((drafts.Count == 0) ? (-1) : 0);
		Loaded += (object _, RoutedEventArgs _) =>
		{
			Fade(root);
		};
	}

	private void RefreshMacros(int index)
	{
		loading = true;
		macroList.Items.Clear();
		foreach (Draft draft in drafts)
		{
			macroList.Items.Add(new TextBlock
			{
				Text = (string.IsNullOrWhiteSpace(draft.Macro.Name) ? "Untitled macro" : draft.Macro.Name),
				TextTrimming = TextTrimming.CharacterEllipsis
			});
		}
		macroList.SelectedIndex = index;
		loading = false;
		Select(index);
	}

	private void UpdateMacroTitle()
	{
		if (current != null && macroList.SelectedItem is TextBlock textBlock)
		{
			textBlock.Text = (string.IsNullOrWhiteSpace(current.Macro.Name) ? "Untitled macro" : current.Macro.Name);
		}
	}

	private void Select(int index)
	{
		current = ((index >= 0 && index < drafts.Count) ? drafts[index] : null);
		loading = true;
		editor.IsEnabled = current != null;
		Button button = duplicateMacro;
		bool isEnabled = (deleteMacro.IsEnabled = current != null);
		button.IsEnabled = isEnabled;
		macroName.Text = current?.Macro.Name ?? "";
		bind.Content = InputEngine.KeyName(current?.Macro.Bind ?? 0);
		enabled.IsChecked = current?.Macro.Enabled ?? false;
		loading = false;
		RenderMode();
		RefreshSteps(-1);
		if (current != null)
		{
			Fade(editor);
		}
	}

	private void RenderMode()
	{
		string text = current?.Macro.Kind;
		(Button, string)[] array = new (Button, string)[3]
		{
			(repeat, "repeat"),
			(hold, "hold"),
			(burst, "burst")
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (button, text2) = array[i];
			((DependencyObject)button).ClearValue(Control.BackgroundProperty);
			((DependencyObject)button).ClearValue(Control.BorderBrushProperty);
			if (text == text2)
			{
				button.SetResourceReference(Control.BackgroundProperty, "AccentSoft");
				button.SetResourceReference(Control.BorderBrushProperty, "Accent");
			}
		}
		TextBlock textBlock = details;
		textBlock.Text = text switch
		{
			"hold" => "Hold one output key until the trigger is released.", 
			"repeat" => "Repeat the action sequence while the trigger is held.", 
			"burst" => "Run the sequence once per activation.", 
			_ => "Select or create a macro.", 
		};
	}

	private void SetMode(string mode)
	{
		if (current != null)
		{
			current.Macro.Kind = mode;
			RenderMode();
			RefreshSteps(stepList.SelectedIndex);
		}
	}

	private void RefreshSteps(int index)
	{
		stepList.Items.Clear();
		if (current != null)
		{
			for (int i = 0; i < current.Steps.Count; i++)
			{
				Step step = current.Steps[i];
				DockPanel dockPanel = new DockPanel
				{
					Cursor = Cursors.SizeAll,
					ToolTip = "Drag to reorder / Alt+Up or Alt+Down"
				};
				TextBlock textBlock = Label("⋮⋮");
				textBlock.Width = 24.0;
				textBlock.Margin = new Thickness(0.0);
				DockAdd(dockPanel, textBlock, Dock.Left);
				TextBlock textBlock2 = Label((i + 1).ToString("00"));
				textBlock2.Width = 34.0;
				textBlock2.Margin = new Thickness(0.0);
				DockAdd(dockPanel, textBlock2, Dock.Left);
				string text;
				if (step.IsWait)
				{
					text = "WAIT";
				}
				else
				{
					text = ((current.Macro.Kind == "hold") ? "HOLD" : "TAP");
				}
				TextBlock textBlock3 = Label(text);
				textBlock3.Width = 55.0;
				textBlock3.Margin = new Thickness(0.0);
				DockAdd(dockPanel, textBlock3, Dock.Left);
				dockPanel.Children.Add(new TextBlock
				{
					Text = (step.IsWait ? $"{step.Wait} ms" : InputEngine.KeyName(step.Key)),
					FontWeight = FontWeights.SemiBold
				});
				stepList.Items.Add(dockPanel);
			}
		}
		if (index >= 0 && index < stepList.Items.Count)
		{
			stepList.SelectedIndex = index;
			stepList.ScrollIntoView(stepList.SelectedItem);
		}
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		if (current == null)
		{
			Button[] array = new Button[5] { addKey, addWait, editStep, duplicateStep, deleteStep };
			for (int i = 0; i < array.Length; i++)
			{
				array[i].IsEnabled = false;
			}
		}
		else
		{
			int selectedIndex = stepList.SelectedIndex;
			int count = current.Steps.Count;
			bool flag = selectedIndex >= 0 && selectedIndex < count;
			bool flag2 = current.Macro.Kind == "hold";
			addKey.IsEnabled = count < 64 && (!flag2 || count == 0);
			addWait.IsEnabled = !flag2 && count > 0 && count < 64;
			Button button = editStep;
			bool isEnabled = (deleteStep.IsEnabled = flag);
			button.IsEnabled = isEnabled;
			duplicateStep.IsEnabled = flag && !flag2 && count < 64;
		}
	}

	private void NewMacro()
	{
		if (drafts.Count >= 50)
		{
			status.Text = "Maximum 50 macros.";
			return;
		}
		Draft item = new Draft(new Macro
		{
			Name = Unique("New macro"),
			Enabled = false
		});
		drafts.Add(item);
		RefreshMacros(drafts.Count - 1);
		macroName.Focus();
		macroName.SelectAll();
	}

	private string Unique(string name)
	{
		string candidate = name;
		int num = 2;
		while (drafts.Any((Draft d) => d.Macro.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
		{
			candidate = $"{name} {num++}";
		}
		return candidate;
	}

	private void DuplicateMacro()
	{
		if (current != null && drafts.Count < 50)
		{
			Draft draft = new Draft(current.Macro);
			draft.Steps = current.Steps.ToList();
			draft.Macro.Name = Unique(current.Macro.Name + " copy");
			draft.Macro.Bind = 0;
			draft.Macro.Enabled = false;
			drafts.Add(draft);
			RefreshMacros(drafts.Count - 1);
		}
	}

	private void DeleteMacro()
	{
		if (current != null)
		{
			int num = drafts.IndexOf(current);
			drafts.RemoveAt(num);
			RefreshMacros(Math.Min(num, drafts.Count - 1));
		}
	}

	private void SetBind()
	{
		if (current == null)
		{
			return;
		}
		KeyDialog keyDialog = new KeyDialog(current.Macro.Bind, isBind: true)
		{
			Owner = this
		};
		if (keyDialog.ShowDialog() == true)
		{
			current.Macro.Bind = keyDialog.Value;
			bind.Content = InputEngine.KeyName(keyDialog.Value);
			if (keyDialog.Value == 0)
			{
				current.Macro.Enabled = false;
				enabled.IsChecked = false;
			}
		}
	}

	private void AddStep(bool wait)
	{
		if (current != null)
		{
			Step step = (wait ? AskWait(30) : AskKey(0));
			if (!(step == null))
			{
				int selectedIndex = stepList.SelectedIndex;
				int index = ((selectedIndex < 0) ? current.Steps.Count : (selectedIndex + 1));
				current.Steps.Insert(index, step);
				RefreshSteps(index);
			}
		}
	}

	private Step? AskKey(int initial)
	{
		KeyDialog keyDialog = new KeyDialog(initial, isBind: false)
		{
			Owner = this
		};
		if (keyDialog.ShowDialog() != true)
		{
			return null;
		}
		return new Step(keyDialog.Value);
	}

	private Step? AskWait(int initial)
	{
		Window w = new Window
		{
			Owner = this,
			Title = "Wait / Delay",
			Width = 350.0,
			SizeToContent = SizeToContent.Height,
			ResizeMode = ResizeMode.NoResize,
			WindowStartupLocation = WindowStartupLocation.CenterOwner,
			Background = Color("#151515"),
			Foreground = Color("#F3F3F3")
		};
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(18.0)
		};
		Chrome(w, stackPanel, resizable: false);
		stackPanel.Children.Add(Label("WAIT AFTER PREVIOUS ACTION (MS)"));
		TextBox input = new TextBox
		{
			Text = initial.ToString()
		};
		stackPanel.Children.Add(input);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Ordinary minimum pause; actual timer resolution applies.",
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 8.0, 0.0, 8.0)
		});
		int result = 0;
		stackPanel.Children.Add(Btn("Save wait", () =>
		{
			if (!int.TryParse(input.Text, out result) || result < 0 || result > 5000)
			{
				MessageBox.Show(w, "Enter 0–5000 ms.");
			}
			else
			{
				w.DialogResult = true;
			}
		}));
		if (w.ShowDialog() != true)
		{
			return null;
		}
		return new Step(0, result);
	}

	private void EditStep()
	{
		if (current == null)
		{
			return;
		}
		int selectedIndex = stepList.SelectedIndex;
		if (selectedIndex >= 0 && selectedIndex < current.Steps.Count)
		{
			Step step = current.Steps[selectedIndex];
			Step step2 = (step.IsWait ? AskWait(step.Wait) : AskKey(step.Key));
			if (step2 != null)
			{
				current.Steps[selectedIndex] = step2;
				RefreshSteps(selectedIndex);
			}
		}
	}

	private void DeleteStep()
	{
		if (current != null)
		{
			int selectedIndex = stepList.SelectedIndex;
			if (selectedIndex >= 0)
			{
				current.Steps.RemoveAt(selectedIndex);
				RefreshSteps(Math.Min(selectedIndex, current.Steps.Count - 1));
			}
		}
	}

	private void DuplicateStep()
	{
		if (current != null)
		{
			int selectedIndex = stepList.SelectedIndex;
			if (selectedIndex >= 0 && current.Steps.Count < 64)
			{
				current.Steps.Insert(selectedIndex + 1, current.Steps[selectedIndex]);
				RefreshSteps(selectedIndex + 1);
			}
		}
	}

	private void Move(int delta)
	{
		if (current != null)
		{
			int selectedIndex = stepList.SelectedIndex;
			int num = selectedIndex + delta;
			if (selectedIndex >= 0 && num >= 0 && num < current.Steps.Count)
			{
				List<Step> steps = current.Steps;
				int index = selectedIndex;
				List<Step> steps2 = current.Steps;
				int index2 = num;
				Step value = current.Steps[num];
				Step value2 = current.Steps[selectedIndex];
				steps[index] = value;
				steps2[index2] = value2;
				RefreshSteps(num);
			}
		}
	}

	private void SaveProfile()
	{
		try
		{
			string text = profileName.Text.Trim();
			if (text.Length == 0 || text.Length > 35 || text.Any((char c) => !char.IsLetterOrDigit(c) && c != ' ' && c != '_' && c != '-'))
			{
				throw new Exception("Enter a valid profile name (1–35 characters).");
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			HashSet<int> hashSet2 = new HashSet<int>();
			List<Macro> list = new List<Macro>();
			foreach (Draft draft in drafts)
			{
				Macro macro = draft.Macro.Copy();
				macro.Name = macro.Name.Trim();
				if (macro.Name.Length == 0 || !hashSet.Add(macro.Name))
				{
					throw new Exception("Use unique, non-empty macro names.");
				}
				List<int> list2 = new List<int>();
				List<int> list3 = new List<int>();
				foreach (Step step in draft.Steps)
				{
					if (step.IsWait)
					{
						if (list2.Count == 0)
						{
							throw new Exception(macro.Name + ": a wait must follow a key.");
						}
						if (list3[list3.Count - 1] + step.Wait > 5000)
						{
							throw new Exception(macro.Name + ": combined wait exceeds 5000 ms.");
						}
						List<int> list4 = list3;
						list4[list4.Count - 1] += step.Wait;
					}
					else
					{
						if (step.Key <= 0 || step.Key > 254 || step.Key == 117)
						{
							throw new Exception(macro.Name + ": invalid key.");
						}
						list2.Add(step.Key);
						list3.Add(0);
					}
				}
				if (list2.Count == 0 || list2.Count > 32)
				{
					throw new Exception(macro.Name + ": use 1–32 key actions.");
				}
				if (macro.Kind == "hold" && (list2.Count != 1 || draft.Steps.Any((Step s) => s.IsWait)))
				{
					throw new Exception(macro.Name + ": Hold key requires one key and no waits.");
				}
				if (macro.Enabled && (macro.Bind == 0 || !hashSet2.Add(macro.Bind)))
				{
					throw new Exception(macro.Name + ": set a unique enabled bind.");
				}
				macro.Actions = list2.ToArray();
				macro.WaitAfter = list3.ToArray();
				list.Add(macro);
			}
			ProfileName = text;
			Macros = list;
			DialogResult = true;
		}
		catch (Exception ex)
		{
			status.Text = ex.Message;
			MessageBox.Show(this, ex.Message, "Overtime");
		}
	}
}
