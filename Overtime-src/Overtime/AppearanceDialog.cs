using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

namespace Overtime;

public sealed class AppearanceDialog : Window
{
	private readonly ThemeSettings original = AppearanceTheme.Current;

	private readonly Dictionary<string, ThemeSettings> themes = new Dictionary<string, ThemeSettings>(AppearanceTheme.Saved, StringComparer.OrdinalIgnoreCase);

	private readonly TextBox hex;

	private readonly TextBox themeName;

	private readonly TextBlock message;

	private readonly TextBlock backgroundName;

	private readonly Slider dim;

	private readonly Slider panelOpacity;

	private readonly Slider intensity;

	private readonly ListBox themeList;

	private readonly CheckBox life;

	private readonly CheckBox engine;

	private string background;

	private bool saved;

	private bool loading;

	public AppearanceDialog()
	{
		Title = "Overtime / Appearance";
		Width = 475.0;
		Height = 680.0;
		MinWidth = 380.0;
		MinHeight = 420.0;
		ResizeMode = ResizeMode.CanResize;
		WindowStartupLocation = WindowStartupLocation.CenterOwner;
		Background = new SolidColorBrush(Color.FromRgb(12, 12, 12));
		FontFamily = new FontFamily("Segoe UI");
		FontSize = 12.0;
		background = original.Background;
		DockPanel dockPanel = (DockPanel)(Content = new DockPanel
		{
			Margin = new Thickness(18.0)
		});
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
		};
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel.Children.Add(stackPanel);
		ButtonFor("Reset", stackPanel, () =>
		{
			SetValues(new ThemeSettings());
		});
		ButtonFor("Cancel", stackPanel, Close);
		Button button = ButtonFor("Save settings", stackPanel, Commit);
		button.SetResourceReference(Control.BackgroundProperty, "Accent");
		button.SetResourceReference(Control.ForegroundProperty, "AccentInk");
		ScrollViewer scrollViewer = new ScrollViewer
		{
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		dockPanel.Children.Add(scrollViewer);
		StackPanel stackPanel2 = (StackPanel)(scrollViewer.Content = new StackPanel
		{
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		});
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Appearance",
			FontSize = 23.0,
			FontWeight = FontWeights.Bold
		});
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Obsidian / make it yours",
			Margin = new Thickness(0.0, 3.0, 0.0, 12.0)
		});
		hex = new TextBox
		{
			Text = original.Accent,
			MaxLength = 7
		};
		message = new TextBlock
		{
			Text = "Preview changes live. Save settings to keep them.",
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
			FontSize = 11.0
		};
		Header(stackPanel2, "ACCENT COLOR");
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = 3
		};
		stackPanel2.Children.Add(uniformGrid);
		(string, string)[] array = new (string, string)[6]
		{
			("Silver", "#D0D0D0"),
			("White", "#FFFFFF"),
			("Purple", "#A78BFA"),
			("Ice", "#93C5FD"),
			("Rose", "#F29BA6"),
			("Mint", "#8ADAB7")
		};
		for (int num = 0; num < array.Length; num++)
		{
			(string, string) item = array[num];
			ButtonFor(item.Item1, uniformGrid, () =>
			{
				hex.Text = item.Item2;
				Preview();
			}).Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(item.Item2));
		}
		DockPanel dockPanel3 = new DockPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(dockPanel3);
		Button button2 = new Button
		{
			Content = "Apply HEX",
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0)
		};
		DockPanel.SetDock(button2, Dock.Right);
		dockPanel3.Children.Add(button2);
		dockPanel3.Children.Add(hex);
		button2.Click += (object _, RoutedEventArgs _) =>
		{
			Preview();
		};
		Header(stackPanel2, "CUSTOM BACKGROUND");
		backgroundName = new TextBlock
		{
			TextTrimming = TextTrimming.CharacterEllipsis,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		stackPanel2.Children.Add(backgroundName);
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(stackPanel4);
		ButtonFor("Choose image…", stackPanel4, Choose);
		ButtonFor("Remove", stackPanel4, () =>
		{
			background = "";
			Preview();
		});
		dim = AddSlider(stackPanel2, "Background dim", 0.35, 0.95, original.Dim);
		panelOpacity = AddSlider(stackPanel2, "Panel opacity", 0.75, 1.0, original.PanelOpacity);
		intensity = AddSlider(stackPanel2, "Accent intensity", 0.06, 0.3, original.AccentIntensity);
		Header(stackPanel2, "LIVE PREVIEW");
		Border border = new Border
		{
			CornerRadius = new CornerRadius(9.0),
			Height = 82.0,
			BorderThickness = new Thickness(1.0),
			BorderBrush = new SolidColorBrush(Color.FromRgb(55, 55, 55)),
			ClipToBounds = true
		};
		border.SetResourceReference(Border.BackgroundProperty, "WindowBackdrop");
		Grid grid = (Grid)(border.Child = new Grid());
		Border border2 = new Border
		{
			CornerRadius = new CornerRadius(9.0)
		};
		border2.SetResourceReference(Border.BackgroundProperty, "BackdropShade");
		grid.Children.Add(border2);
		Border border3 = new Border
		{
			Padding = new Thickness(10.0),
			Margin = new Thickness(10.0),
			CornerRadius = new CornerRadius(6.0)
		};
		border3.SetResourceReference(Border.BackgroundProperty, "Surface");
		DockPanel dockPanel4 = (DockPanel)(border3.Child = new DockPanel());
		CheckBox element = new CheckBox
		{
			IsChecked = true,
			IsHitTestVisible = false,
			VerticalAlignment = VerticalAlignment.Center
		};
		DockPanel.SetDock(element, Dock.Right);
		dockPanel4.Children.Add(element);
		TextBlock textBlock = new TextBlock
		{
			Text = "overtime.  /  Obsidian",
			FontWeight = FontWeights.SemiBold
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
		dockPanel4.Children.Add(textBlock);
		grid.Children.Add(border3);
		stackPanel2.Children.Add(border);
		Header(stackPanel2, "SAVED THEMES");
		themeList = new ListBox
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 5.0),
			MinHeight = 36.0,
			MaxHeight = 90.0,
			Background = new SolidColorBrush(Color.FromRgb(32, 32, 32)),
			Foreground = new SolidColorBrush(Colors.White),
			BorderBrush = new SolidColorBrush(Color.FromRgb(52, 52, 52))
		};
		stackPanel2.Children.Add(themeList);
		RefreshThemes();
		StackPanel stackPanel5 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(stackPanel5);
		ButtonFor("Load selected", stackPanel5, () =>
		{
			if (themeList.SelectedItem is string key && themes.TryGetValue(key, out ThemeSettings value))
			{
				SetValues(value);
			}
		});
		ButtonFor("Delete selected", stackPanel5, () =>
		{
			if (themeList.SelectedItem is string key)
			{
				themes.Remove(key);
				RefreshThemes();
			}
		});
		DockPanel dockPanel5 = new DockPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		stackPanel2.Children.Add(dockPanel5);
		Button button3 = new Button
		{
			Content = "Save as",
			Margin = new Thickness(6.0, 0.0, 0.0, 0.0)
		};
		DockPanel.SetDock(button3, Dock.Right);
		dockPanel5.Children.Add(button3);
		themeName = new TextBox
		{
			ToolTip = "Name for a saved theme"
		};
		dockPanel5.Children.Add(themeName);
		button3.Click += (object _, RoutedEventArgs _) =>
		{
			string text = themeName.Text.Trim();
			if (text.Length == 0 || text.Length > 40)
			{
				message.Text = "Enter a theme name (1–40 characters).";
			}
			else if (Preview())
			{
				themes[text] = AppearanceTheme.Current;
				RefreshThemes();
				themeList.SelectedItem = text;
				message.Text = "Theme staged. Save settings to keep it.";
			}
		};
		Header(stackPanel2, "SOUND FEEDBACK");
		life = AddToggle(stackPanel2, "Open / close sounds", Feedback.Lifecycle);
		engine = AddToggle(stackPanel2, "Enable / disable sounds", Feedback.Engine);
		stackPanel2.Children.Add(message);
		backgroundName.Text = BackgroundLabel();
		Slider[] array2 = new Slider[3] { dim, panelOpacity, intensity };
		for (int num = 0; num < array2.Length; num++)
		{
			array2[num].ValueChanged += (object _, RoutedPropertyChangedEventArgs<double> _) =>
			{
				if (!loading)
				{
					Preview();
				}
			};
		}
		Closed += (object? _, EventArgs _) =>
		{
			if (!saved)
			{
				AppearanceTheme.TryApply(original);
			}
		};
	}

	private static void Header(Panel p, string text)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			FontSize = 10.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 14.0, 0.0, 6.0)
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
		p.Children.Add(textBlock);
	}

	private static Button ButtonFor(string text, Panel p, Action run)
	{
		Button button = new Button
		{
			Content = text,
			Margin = new Thickness(0.0, 0.0, 5.0, 5.0)
		};
		button.Click += (object _, RoutedEventArgs _) =>
		{
			run();
		};
		p.Children.Add(button);
		return button;
	}

	private static Slider AddSlider(Panel p, string title, double min, double max, double value)
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		TextBlock number = new TextBlock
		{
			Text = $"{value:P0}",
			Width = 43.0,
			TextAlignment = TextAlignment.Right
		};
		DockPanel.SetDock(number, Dock.Right);
		dockPanel.Children.Add(number);
		dockPanel.Children.Add(new TextBlock
		{
			Text = title
		});
		p.Children.Add(dockPanel);
		Slider s = new Slider
		{
			Minimum = min,
			Maximum = max,
			Value = value,
			Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
		};
		s.ValueChanged += (object _, RoutedPropertyChangedEventArgs<double> _) =>
		{
			number.Text = $"{s.Value:P0}";
		};
		p.Children.Add(s);
		return s;
	}

	private static CheckBox AddToggle(Panel p, string title, bool on)
	{
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 8.0)
		};
		CheckBox checkBox = new CheckBox
		{
			IsChecked = on,
			VerticalAlignment = VerticalAlignment.Center
		};
		DockPanel.SetDock(checkBox, Dock.Right);
		dockPanel.Children.Add(checkBox);
		dockPanel.Children.Add(new TextBlock
		{
			Text = title
		});
		p.Children.Add(dockPanel);
		return checkBox;
	}

	private void RefreshThemes()
	{
		themeList.ItemsSource = themes.Keys.OrderBy((string x) => x).ToList();
		if (themeList.Items.Count > 0)
		{
			themeList.SelectedIndex = 0;
		}
	}

	private string BackgroundLabel()
	{
		if (!string.IsNullOrEmpty(background))
		{
			return "Custom image selected (stored locally)";
		}
		return "No image / solid black";
	}

	private void Choose()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Title = "Choose a background",
			Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*"
		};
		if (openFileDialog.ShowDialog(this) != true)
		{
			return;
		}
		try
		{
			background = AppearanceTheme.ImportImage(openFileDialog.FileName);
			Preview();
		}
		catch (Exception ex)
		{
			message.Text = "Image could not be loaded: " + ex.Message;
		}
	}

	private void SetValues(ThemeSettings t)
	{
		loading = true;
		hex.Text = t.Accent;
		background = t.Background;
		dim.Value = t.Dim;
		panelOpacity.Value = t.PanelOpacity;
		intensity.Value = t.AccentIntensity;
		loading = false;
		Preview();
	}

	private bool Preview()
	{
		bool flag = AppearanceTheme.TryApply(new ThemeSettings(hex.Text, background, dim.Value, panelOpacity.Value, intensity.Value));
		backgroundName.Text = BackgroundLabel();
		message.Text = (flag ? "Preview applied. Save settings to keep it." : "Use a readable light HEX color or choose a valid image.");
		return flag;
	}

	private void Commit()
	{
		if (!Preview())
		{
			return;
		}
		bool lifecycle = Feedback.Lifecycle;
		bool flag = Feedback.Engine;
		try
		{
			Feedback.Lifecycle = life.IsChecked == true;
			Feedback.Engine = engine.IsChecked == true;
			Feedback.Save();
			AppearanceTheme.Save(themes);
			saved = true;
			Close();
		}
		catch (Exception ex)
		{
			Feedback.Lifecycle = lifecycle;
			Feedback.Engine = flag;
			try
			{
				Feedback.Save();
			}
			catch
			{
			}
			message.Text = "Save failed: " + ex.Message;
		}
	}
}
