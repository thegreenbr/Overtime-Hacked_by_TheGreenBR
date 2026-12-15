using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Overtime.Engine;

namespace Overtime;

public partial class MainWindow : Window, IComponentConnector
{
	private int anchorCalibration;

	private List<Profile> profiles;

	private Profile current;

	private DesktopEngineHost? engine;

	private Macro? capture;

	private System.Windows.Controls.Button? captureButton;

	private bool resume;

	private bool loading;

	private bool storageOk = true;

	private bool creditsOpen;

	private string bindWarning = "";

	private NotifyIcon? tray;

	private TrayMenu? trayMenu;

	private Icon? trayIcon;

	private bool started;

	private bool lastEngineOn;

	private bool closing;

	private bool cleanupComplete;

	private readonly DispatcherTimer captureTimeout = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(15L)
	};

	private void RenderAnchor()
	{
		AnchorPanel.Visibility = ((!current.IsControl) ? Visibility.Collapsed : Visibility.Visible);
		AnchorCalibrate.Content = ((current.AnchorTemplate == null) ? "Calibrate title" : "Recalibrate title");
		AnchorPanel.IsEnabled = storageOk;
	}

	private async void CalibrateAnchor(object sender, RoutedEventArgs e)
	{
		if (closing || !storageOk || !current.IsControl || engine == null)
		{
			return;
		}
		CancelCapture(restart: false);
		engine.Stop();
		int ticket = ++anchorCalibration;
		Profile selected = current;
		SetStatus("Engine off. Within 4 seconds, focus the allowed window and point at the center of Shark Anchor.");
		await Task.Delay(4000);
		if (ticket != anchorCalibration || closing || current != selected || engine.Active)
		{
			return;
		}
		AnchorTemplate anchorTemplate;
		try
		{
			anchorTemplate = await Task.Run((Func<AnchorTemplate>)AnchorPixels.Calibrate);
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error("Calibrate title", ex);
			anchorTemplate = null;
		}
		if (ticket != anchorCalibration || closing || current != selected || engine.Active)
		{
			return;
		}
		if ((object)anchorTemplate == null || !anchorTemplate.Valid)
		{
			SetStatus("Calibration failed. Use a visible, contrasting title fully inside the allowed window.");
			return;
		}
		selected.AnchorTemplate = anchorTemplate;
		if (!Save())
		{
			Render();
			return;
		}
		Render();
		SetStatus("Title calibrated. Enable the engine manually.");
	}

	private static System.Windows.Media.Brush B(string hex)
	{
		return (System.Windows.Media.Brush)new BrushConverter().ConvertFromString(hex);
	}

	public MainWindow()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected Obj, but got Unknown
		InitializeComponent();
		if (BuildFlavor.DesktopQA)
		{
			Title = "Overtime / Desktop QA";
			BuildLabel.Text = "DESKTOP QA / 1.0.0 — Closed Beta";
		}
		AppearanceTheme.Load();
		Feedback.Load();
		try
		{
			profiles = Profiles.Load();
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error("Load profiles", ex);
			profiles = Profiles.Defaults();
			storageOk = false;
			ProfileRecoveryDialog.Show(ex);
		}
		current = profiles[0];
		captureTimeout.Tick += (object? _, EventArgs _) =>
		{
			CancelCapture(restart: true);
		};
		Loaded += (object _, RoutedEventArgs _) =>
		{
			if (!started)
			{
				started = true;
				SetupTray();
				try
				{
					engine = new DesktopEngineHost();
					engine.Emergency += () =>
					{
						((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
						{
							anchorCalibration++;
							CancelCapture(restart: false);
							SetStatus("Emergency stop.", sound: true);
						}), Array.Empty<object>());
					};
					engine.ToggleRequested += ToggleEngineCore;
					engine.Error += (string s) =>
					{
						DiagnosticsLog.Write("ERROR", "Input engine: " + s);
						((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
						{
							SetStatus(s, sound: true);
						}), Array.Empty<object>());
					};
					engine.Diagnostic += (string s) =>
					{
						((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
						{
							SetStatus(s);
						}), Array.Empty<object>());
					};
					engine.ManualStop += () =>
					{
						((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)(Action)(() =>
						{
							CancelCapture(restart: false);
							SetStatus("All actions stopped.", sound: true);
						}), Array.Empty<object>());
					};
					SetStatus((!storageOk) ? "Profile recovery required / restart Overtime." : (BuildFlavor.DesktopQA ? "Desktop QA / Notepad only. Enable manually." : "Compatibility test / Notepad, Roblox, Studio. Enable manually."));
				}
				catch (Exception ex2)
				{
					DiagnosticsLog.Error("Initialize engine", ex2);
					SetStatus(ex2.Message);
				}
				Feedback.Play("Open");
				FadeIn(WindowContent, 0.0, 380);
			}
		};
		Deactivated += (object? _, EventArgs _) =>
		{
			CancelCapture(!closing);
		};
		Closed += (object? _, EventArgs _) =>
		{
			CleanupAfterClose();
		};
		Render();
		SetStatus("Ready — starting engine.");
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		base.OnClosing(e);
		if (!e.Cancel && !closing)
		{
			closing = true;
			resume = false;
			captureTimeout.Stop();
			TryCleanup("Cancel bind capture", () =>
			{
				CancelCapture(restart: false);
			});
			TryCleanup("Stop engine on close", () =>
			{
				engine?.Stop();
			});
		}
	}

	private static void TryCleanup(string operation, Action cleanup)
	{
		try
		{
			cleanup();
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error(operation, ex);
		}
	}

	private void CleanupAfterClose()
	{
		if (cleanupComplete)
		{
			return;
		}
		cleanupComplete = true;
		closing = true;
		resume = false;
		captureTimeout.Stop();
		DesktopEngineHost host = engine;
		engine = null;
		TryCleanup("Dispose engine", () =>
		{
			host?.Dispose();
		});
		TryCleanup("Save profiles on close", () =>
		{
			Save();
		});
		TryCleanup("Dispose tray", DisposeTray);
		if (started)
		{
			TryCleanup("Play close sound", () =>
			{
				Feedback.Play("Close", preview: false, sync: true);
			});
		}
		TryCleanup("Dispose feedback", Feedback.Dispose);
	}

	private void FadeIn(UIElement element, double from, int milliseconds)
	{
		element.BeginAnimation(UIElement.OpacityProperty, null);
		element.Opacity = 1.0;
		if (SystemParameters.ClientAreaAnimation)
		{
			element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(from, 1.0, TimeSpan.FromMilliseconds(milliseconds))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				},
				FillBehavior = FillBehavior.Stop
			}, HandoffBehavior.SnapshotAndReplace);
		}
	}

	private void AnimateProfile()
	{
		FadeIn(ProfileContent, 0.12, 350);
		TranslateTransform translateTransform = new TranslateTransform();
		ProfileContent.RenderTransform = translateTransform;
		if (SystemParameters.ClientAreaAnimation)
		{
			translateTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10.0, 0.0, TimeSpan.FromMilliseconds(350L))
			{
				EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				},
				FillBehavior = FillBehavior.Stop
			});
		}
	}

	private static void AttachRowHover(Border host, Grid row)
	{
		Border overlay = new Border
		{
			CornerRadius = new CornerRadius(5.0),
			Opacity = 0.0,
			IsHitTestVisible = false,
			Margin = new Thickness(-4.0, -1.0, 0.0, -1.0)
		};
		overlay.SetResourceReference(Border.BackgroundProperty, "Accent");
		Grid.SetColumnSpan(overlay, 4);
		row.Children.Insert(0, overlay);
		int animationRevision = 0;
		host.Unloaded += (object _, RoutedEventArgs _) =>
		{
			animationRevision++;
			overlay.BeginAnimation(UIElement.OpacityProperty, null);
			overlay.Opacity = 0.0;
		};
		host.MouseEnter += (object _, System.Windows.Input.MouseEventArgs _) =>
		{
			Show(0.1, 220);
		};
		host.MouseLeave += (object _, System.Windows.Input.MouseEventArgs _) =>
		{
			Show(0.0, 260);
		};
		void Show(double to, int ms)
		{
			int revision = ++animationRevision;
			double opacity = overlay.Opacity;
			overlay.BeginAnimation(UIElement.OpacityProperty, null);
			overlay.Opacity = to;
			if (SystemParameters.ClientAreaAnimation)
			{
				DoubleAnimation doubleAnimation = new DoubleAnimation(opacity, to, TimeSpan.FromMilliseconds(ms))
				{
					EasingFunction = new CubicEase
					{
						EasingMode = EasingMode.EaseOut
					},
					FillBehavior = FillBehavior.Stop
				};
				doubleAnimation.Completed += (object? _, EventArgs _) =>
				{
					if (revision == animationRevision)
					{
						overlay.BeginAnimation(UIElement.OpacityProperty, null);
					}
				};
				overlay.BeginAnimation(UIElement.OpacityProperty, doubleAnimation, HandoffBehavior.SnapshotAndReplace);
			}
		}
	}

	private bool Save()
	{
		if (!storageOk)
		{
			StatusText.Text = "Profile recovery required / changes not saved.";
			return false;
		}
		try
		{
			Profiles.Save(profiles);
			return true;
		}
		catch (Exception ex)
		{
			storageOk = false;
			DiagnosticsLog.Error("Save profiles", ex);
			StatusText.Text = "Save failed / restart after checking profile files: " + ex.Message;
			return false;
		}
	}

	private void SetStatus(string text, bool sound = false)
	{
		if (!closing)
		{
			bool flag = engine?.Active ?? false;
			bool flag2 = flag != lastEngineOn;
			if (sound & flag2)
			{
				Feedback.Play(flag ? "Enable" : "Disable");
			}
			lastEngineOn = flag;
			if (tray != null)
			{
				tray.Text = (flag ? "Overtime — engine active" : "Overtime — engine offline");
			}
			EngineStatus.Text = (flag ? "●  ENGINE / ACTIVE" : "○  ENGINE / OFFLINE");
			EngineStatus.SetResourceReference(TextBlock.ForegroundProperty, flag ? "Accent" : "Muted");
			EngineButton.Content = (flag ? "OFF" : "ON");
			RefreshTray();
			StatusText.Text = ((flag && bindWarning.Length > 0) ? (text + " | " + bindWarning) : text);
			if (flag2 && IsLoaded && IsVisible)
			{
				FadeIn(EngineStatus, 0.25, 300);
				FadeIn(EngineButton, 0.45, 300);
			}
		}
	}

	private void Start(bool sound = false)
	{
		anchorCalibration++;
		if (closing)
		{
			return;
		}
		if (!storageOk)
		{
			SetStatus("Profile recovery required / engine offline.");
			return;
		}
		bindWarning = "";
		try
		{
			BindScope.Selection selection = BindScope.Resolve(profiles[0], creditsOpen ? null : current);
			if (selection.Conflicts.Count > 0)
			{
				bindWarning = string.Join("; ", selection.Conflicts.Select((BindScope.Conflict c) => $"{InputEngine.KeyName(c.Skipped.Bind)}: {c.Skipped.Name} skipped ({c.Owner.Name} priority)"));
				DiagnosticsLog.Write("WARN", "Bind conflicts: " + bindWarning);
			}
			engine?.Start(selection.Active, AnchorRules.Create(creditsOpen ? null : current, selection.Active));
			DesktopEngineHost? desktopEngineHost = engine;
			SetStatus((desktopEngineHost != null && desktopEngineHost.Active) ? $"{(creditsOpen ? "General" : current.Name)} / {selection.Active.Count} actions — compatibility test" : "Input engine unavailable.", sound);
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error("Start engine", ex);
			engine?.Stop();
			SetStatus(ex.Message, sound);
		}
	}

	private void SetMacroEnabled(Macro m, bool enabled, System.Windows.Controls.CheckBox check)
	{
		if (loading || closing)
		{
			return;
		}
		if (enabled && (m.Bind <= 0 || m.Bind > 254 || m.Bind == 117 || m.Bind == engine?.ToggleKey))
		{
			loading = true;
			try
			{
				check.IsChecked = m.Enabled;
			}
			finally
			{
				loading = false;
			}
			SetStatus((m.Bind <= 0) ? "Set a bind before enabling this action." : "Choose a valid, non-reserved bind before enabling this action.");
			return;
		}
		bool refresh = false;
		Update(() =>
		{
			m.Enabled = enabled;
			if (enabled && m.Bind > 0)
			{
				foreach (Macro item in current.Macros.Where((Macro x) => x != m && x.Enabled && x.Bind == m.Bind))
				{
					item.Enabled = false;
					refresh = true;
				}
			}
		});
		if (refresh)
		{
			Render();
		}
	}

	private void Update(Action action)
	{
		anchorCalibration++;
		if (!closing)
		{
			bool flag = engine?.Active ?? false;
			engine?.Stop();
			action();
			if (!Save())
			{
				SetStatus("Profile recovery required / changes not saved.", sound: true);
			}
			else if (flag)
			{
				Start();
			}
			else
			{
				SetStatus("Settings saved / engine offline.");
			}
		}
	}

	private void Render()
	{
		creditsOpen = false;
		CreditsContent.Visibility = Visibility.Collapsed;
		ProfileContent.Visibility = Visibility.Visible;
		loading = true;
		Navigation.Children.Clear();
		foreach (Profile p in profiles)
		{
			System.Windows.Controls.Button button = new System.Windows.Controls.Button
			{
				Content = ProfileLabel(p),
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Left,
				Background = (System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("NavSurface"),
				Foreground = B((p == current) ? "#F5F5F5" : "#B9B9B9"),
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0),
				Padding = new Thickness(8.0, 7.0, 8.0, 7.0)
			};
			button.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "NavSurface");
			if (p == current)
			{
				button.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "AccentSoft");
				button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "Accent");
				button.SetResourceReference(System.Windows.Controls.Control.BorderBrushProperty, "Accent");
			}
			button.Click += (object _, RoutedEventArgs _) =>
			{
				SelectProfile(p);
			};
			Navigation.Children.Add(button);
		}
		ProfileTitle.Text = current.Name;
		ProfileSubtitle.Text = ((current == profiles[0]) ? "Universal input configuration." : "Special actions / shared General settings.");
		SharedNote.Visibility = ((current == profiles[0]) ? Visibility.Collapsed : Visibility.Visible);
		RenderAnchor();
		EditButton.IsEnabled = true;
		DeleteButton.IsEnabled = current != profiles[0];
		DeleteButton.ToolTip = ((current == profiles[0]) ? "General is the shared base. Edit actions to remove its macros." : "Delete this profile");
		bool flag = current.Macros.Any((Macro m2) => Profiles.HasSequenceWait(current, m2));
		DelayHeaderColumn.Width = new GridLength(flag ? 64 : 0);
		DelayHeader.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		ActionRows.Children.Clear();
		foreach (Macro macro in current.Macros)
		{
			Macro m = macro;
			Grid grid = new Grid
			{
				Margin = new Thickness(0.0, 1.0, 0.0, 1.0)
			};
			GridLength[] array = new GridLength[4]
			{
				new GridLength(1.0, GridUnitType.Star),
				new GridLength(90.0),
				new GridLength(flag ? 64 : 0),
				new GridLength(44.0)
			};
			foreach (GridLength width in array)
			{
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = width
				});
			}
			TextBlock element = new TextBlock
			{
				Text = m.Name,
				TextTrimming = TextTrimming.CharacterEllipsis,
				ToolTip = ((m.Kind == "hold") ? "Hold the bind to hold the output key; release to release." : (m.IsBasicRepeat ? "While holding: four taps per cycle. Release to stop." : m.Name)),
				Margin = new Thickness(0.0, 0.0, 5.0, 0.0)
			};
			grid.Children.Add(element);
			System.Windows.Controls.Button bind = new System.Windows.Controls.Button
			{
				Content = InputEngine.KeyName(m.Bind),
				Margin = new Thickness(0.0, 0.0, 7.0, 0.0),
				Background = B("#242424")
			};
			bind.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "Accent");
			Grid.SetColumn(bind, 1);
			grid.Children.Add(bind);
			bind.Click += (object _, RoutedEventArgs _) =>
			{
				BeginCapture(m, bind);
			};
			bool sequenceWait = Profiles.HasSequenceWait(current, m);
			int min;
			System.Windows.Controls.TextBox delay;
			if (flag & sequenceWait)
			{
				min = ((!sequenceWait) ? 20 : 0);
				delay = new System.Windows.Controls.TextBox
				{
					ToolTip = (sequenceWait ? "Minimum wait after the second action (ms); timer resolution applies." : "Interval between four-tap cycles (ms)"),
					Text = ReadDelay().ToString(),
					Margin = new Thickness(0.0, 0.0, 7.0, 0.0),
					HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
				};
				Grid.SetColumn(delay, 2);
				grid.Children.Add(delay);
				delay.LostKeyboardFocus += (object _, KeyboardFocusChangedEventArgs _) =>
				{
					Commit();
				};
				delay.KeyDown += (object _, System.Windows.Input.KeyEventArgs e) =>
				{
					//IL_0001: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Invalid comparison between Unknown and I4
					if ((int)e.Key == 6)
					{
						Commit();
						e.Handled = true;
					}
				};
			}
			System.Windows.Controls.CheckBox check = new System.Windows.Controls.CheckBox
			{
				IsChecked = m.Enabled,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(check, 3);
			grid.Children.Add(check);
			check.Checked += (object _, RoutedEventArgs _) =>
			{
				SetMacroEnabled(m, enabled: true, check);
			};
			check.Unchecked += (object _, RoutedEventArgs _) =>
			{
				SetMacroEnabled(m, enabled: false, check);
			};
			Border border = new Border
			{
				CornerRadius = new CornerRadius(6.0),
				Padding = new Thickness(7.0, 3.0, 2.0, 3.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 3.0),
				Child = grid
			};
			border.SetResourceReference(Border.BackgroundProperty, "RowSurface");
			AttachRowHover(border, grid);
			ActionRows.Children.Add(border);
			void Commit()
			{
				if (!loading)
				{
					if (!int.TryParse(delay.Text, out var v) || v < min || v > 5000)
					{
						delay.Text = ReadDelay().ToString();
						SetStatus($"Delay must be {min}–5000 ms.");
					}
					else if (v != ReadDelay())
					{
						Update(() =>
						{
							if (sequenceWait)
							{
								Profiles.SetSequenceWait(m, v);
							}
							else
							{
								m.Delay = v;
							}
						});
					}
				}
			}
			int ReadDelay()
			{
				if (!sequenceWait)
				{
					return m.Delay;
				}
				return m.WaitAfterAt(1);
			}
		}
		loading = false;
	}

	private void SelectProfile(Profile profile)
	{
		if (!closing && profiles.Contains(profile) && (current != profile || creditsOpen))
		{
			CancelCapture(restart: false);
			Update(() =>
			{
				current = profile;
				creditsOpen = false;
			});
			Render();
			AnimateProfile();
		}
	}

	private void BeginCapture(Macro m, System.Windows.Controls.Button button)
	{
		anchorCalibration++;
		if (closing)
		{
			return;
		}
		CancelCapture(restart: true);
		if (engine == null)
		{
			SetStatus("Input engine unavailable.");
			return;
		}
		resume = engine.Active;
		engine.Stop();
		capture = m;
		captureButton = button;
		button.Content = "Press a key…";
		engine.BeginCapture(new WindowInteropHelper(this).Handle, (int key) =>
		{
			if (IsActive)
			{
				ApplyCapturedKey(key);
			}
		});
		captureTimeout.Start();
		SetStatus("Press a key or mouse button / Esc cancels.");
	}

	private void ApplyCapturedKey(int key)
	{
		if (closing || capture == null)
		{
			return;
		}
		if (key == 27)
		{
			CancelCapture(restart: true);
			return;
		}
		if (key == engine?.ToggleKey)
		{
			SetStatus("Backslash is reserved for engine toggle. Choose another key.");
			return;
		}
		if (key == 117)
		{
			SetStatus("F6 is reserved for emergency stop. Choose another key.");
			return;
		}
		if (capture.Enabled && current.Macros.Any((Macro x) => x != capture && x.Enabled && x.Bind == key))
		{
			SetStatus("Bind already enabled in this profile. Choose another key or disable the other action.");
			return;
		}
		capture.Bind = key;
		bool flag = Save();
		CancelCapture(flag);
		if (!flag)
		{
			SetStatus("Profile recovery required / changes not saved.");
		}
	}

	private void CancelCapture(bool restart)
	{
		if (capture != null)
		{
			engine?.EndCapture();
			captureTimeout.Stop();
			if (captureButton != null)
			{
				captureButton.Content = InputEngine.KeyName(capture.Bind);
			}
			capture = null;
			captureButton = null;
			bool flag = resume;
			resume = false;
			if ((restart & flag) && !closing)
			{
				Start();
			}
			else
			{
				SetStatus("Bind capture finished.");
			}
		}
	}

	private void ToggleEngine(object s, RoutedEventArgs e)
	{
		ToggleEngineCore();
	}

	private void ToggleEngineCore()
	{
		if (!closing)
		{
			CancelCapture(restart: false);
			DesktopEngineHost? desktopEngineHost = engine;
			if (desktopEngineHost != null && desktopEngineHost.Active)
			{
				engine.Stop();
				SetStatus("All actions stopped.", sound: true);
			}
			else
			{
				Start(sound: true);
			}
		}
	}

	private void NewProfile(object s, RoutedEventArgs e)
	{
		CancelCapture(restart: true);
		ProfileDialog dlg = new ProfileDialog("New profile", (current == profiles[0]) ? new List<Macro>() : current.Macros.Select((Macro x) => x.Copy()).ToList(), create: true)
		{
			Owner = this
		};
		if (dlg.ShowDialog() != true)
		{
			return;
		}
		if (profiles.Any((Profile x) => x.Name.Equals(dlg.ProfileName, StringComparison.OrdinalIgnoreCase)))
		{
			SetStatus("Profile already exists.");
			return;
		}
		Update(() =>
		{
			current = new Profile
			{
				Name = dlg.ProfileName,
				Custom = true,
				Macros = dlg.Macros
			};
			creditsOpen = false;
			profiles.Add(current);
		});
		Render();
	}

	private void EditProfile(object s, RoutedEventArgs e)
	{
		if (creditsOpen)
		{
			return;
		}
		CancelCapture(restart: true);
		ProfileDialog dlg = new ProfileDialog(current.Name, current.Macros.Select((Macro x) => x.Copy()).ToList(), create: false)
		{
			Owner = this
		};
		if (dlg.ShowDialog() == true)
		{
			Update(() =>
			{
				current.Macros = dlg.Macros;
			});
			Render();
		}
	}

	private void DeleteProfile(object s, RoutedEventArgs e)
	{
		if (!creditsOpen && current != profiles[0] && System.Windows.MessageBox.Show("Delete " + current.Name + "?", "Overtime", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
		{
			CancelCapture(restart: false);
			Update(() =>
			{
				profiles.Remove(current);
				current = profiles[0];
			});
			Render();
		}
	}

	private StackPanel ProfileLabel(Profile p)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = System.Windows.Controls.Orientation.Horizontal
		};
		string source = p.Name switch
		{
			"General" => "M 2,2 H 9 V 9 H 2 Z M 13,2 H 20 V 9 H 13 Z M 2,13 H 9 V 20 H 2 Z M 13,13 H 20 V 20 H 13 Z", 
			"Portal" => "M 11,1 C 17,1 22,6 22,11 C 22,17 17,21 11,21 C 5,21 1,17 1,11 C 1,7 5,3 10,3 C 16,3 19,7 19,11 C 19,15 15,18 11,18 C 7,18 4,15 4,11 C 4,8 7,6 10,6 C 14,6 16,8 16,11 C 16,13 14,15 11,15", 
			"Control" => "M 11,1 L 21,6 L 21,16 L 11,21 L 1,16 L 1,6 Z M 1,6 L 11,11 L 21,6 M 11,11 L 11,21", 
			"Rumble" => "M 12,1 L 3,12 L 10,12 L 8,21 L 20,8 L 12,8 Z", 
			"Sound" => "M 2,9 V 13 M 6,5 V 17 M 11,1 V 21 M 16,5 V 17 M 20,9 V 13", 
			_ => "M 11,1 L 14,8 L 21,11 L 14,14 L 11,21 L 8,14 L 1,11 L 8,8 Z", 
		};
		System.Windows.Shapes.Path path = new System.Windows.Shapes.Path
		{
			Data = Geometry.Parse(source),
			Width = 16.0,
			Height = 16.0,
			Stretch = Stretch.Uniform,
			StrokeThickness = 1.4,
			StrokeLineJoin = PenLineJoin.Round,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		path.SetResourceReference(Shape.StrokeProperty, (p == current) ? "Accent" : "Muted");
		stackPanel.Children.Add(path);
		TextBlock textBlock = new TextBlock
		{
			Text = p.Name,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxWidth = 87.0,
			ToolTip = p.Name
		};
		textBlock.SetResourceReference(TextBlock.ForegroundProperty, (p == current) ? "Accent" : "Fg");
		stackPanel.Children.Add(textBlock);
		return stackPanel;
	}

	private void OpenCredits(object s, RoutedEventArgs e)
	{
		CancelCapture(restart: true);
		if (creditsOpen)
		{
			Update(() =>
			{
				creditsOpen = false;
			});
			Render();
			AnimateProfile();
			return;
		}
		if (!creditsOpen)
		{
			bool num = engine?.Active ?? false;
			engine?.Stop();
			creditsOpen = true;
			if (num)
			{
				Start();
			}
			else
			{
				SetStatus("Credits / General only when enabled.");
			}
		}
		ProfileContent.Visibility = Visibility.Collapsed;
		CreditsContent.Visibility = Visibility.Visible;
		System.Windows.Controls.Button editButton = EditButton;
		bool isEnabled = (DeleteButton.IsEnabled = false);
		editButton.IsEnabled = isEnabled;
		FadeIn(CreditsContent, 0.12, 350);
	}

	private void OpenCreditLink(object s, RequestNavigateEventArgs e)
	{
		e.Handled = true;
		try
		{
			Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri)
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
			SetStatus("Could not open link.");
		}
	}

	private void OpenAppearance(object s, RoutedEventArgs e)
	{
		CancelCapture(restart: true);
		AppearanceDialog appearanceDialog = new AppearanceDialog();
		appearanceDialog.Owner = this;
		appearanceDialog.ShowDialog();
	}

	private void DragTitle(object s, MouseButtonEventArgs e)
	{
		object originalSource = e.OriginalSource;
		DependencyObject val = (DependencyObject)((originalSource is DependencyObject) ? originalSource : null);
		if (val != null)
		{
			while (val != null)
			{
				if (val is System.Windows.Controls.Button)
				{
					return;
				}
				val = ((val is Visual) ? VisualTreeHelper.GetParent(val) : LogicalTreeHelper.GetParent(val));
			}
		}
		if (e.ClickCount == 2)
		{
			ToggleMaximize();
		}
		else if (e.LeftButton == MouseButtonState.Pressed && WindowState == WindowState.Normal)
		{
			DragMove();
		}
	}

	private void ToggleMaximize()
	{
		WindowState = ((WindowState != WindowState.Maximized) ? WindowState.Maximized : WindowState.Normal);
	}

	private void Maximize(object s, RoutedEventArgs e)
	{
		ToggleMaximize();
	}

	private void SetupTray()
	{
		try
		{
			using Stream stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Overtime.ico")).Stream;
			using Icon icon = new Icon(stream);
			trayIcon = (Icon)icon.Clone();
			trayMenu = new TrayMenu(BuildLabel.Text, RefreshTray, () =>
			{
				RunTrayCommand(RestoreWindow);
			}, () =>
			{
				RunTrayCommand(ToggleEngineCore);
			}, (Profile profile) =>
			{
				RunTrayCommand(() =>
				{
					SelectProfile(profile);
				});
			}, () =>
			{
				RunTrayCommand(Close);
			});
			tray = new NotifyIcon
			{
				Icon = trayIcon,
				Text = "Overtime",
				ContextMenuStrip = trayMenu,
				Visible = true
			};
			tray.DoubleClick += (object? _, EventArgs _) =>
			{
				((DispatcherObject)this).Dispatcher.BeginInvoke((Delegate)new Action(RestoreWindow), Array.Empty<object>());
			};
		}
		catch (Exception ex)
		{
			DiagnosticsLog.Error("Initialize tray", ex);
			DisposeTray();
		}
	}

	private void RefreshTray()
	{
		if (!closing && trayMenu != null)
		{
			trayMenu.RefreshState(profiles, creditsOpen ? profiles[0] : current, engine?.Active ?? false, engine != null && storageOk, !ComponentDispatcher.IsThreadModal);
		}
	}

	private void RunTrayCommand(Action action)
	{
		if (!closing && !ComponentDispatcher.IsThreadModal)
		{
			action();
		}
	}

	private void DisposeTray()
	{
		NotifyIcon notification = tray;
		TrayMenu trayMenu = this.trayMenu;
		Icon icon = trayIcon;
		tray = null;
		this.trayMenu = null;
		trayIcon = null;
		if (notification != null)
		{
			TryCleanup("Hide tray icon", () =>
			{
				notification.Visible = false;
			});
			TryCleanup("Dispose tray notification", notification.Dispose);
		}
		if (trayMenu != null)
		{
			TryCleanup("Dispose tray menu", trayMenu.Dispose);
		}
		if (icon != null)
		{
			TryCleanup("Dispose tray icon", icon.Dispose);
		}
	}

	private void RestoreWindow()
	{
		if (!closing)
		{
			bool num = !IsVisible || WindowState == WindowState.Minimized;
			Show();
			WindowState = WindowState.Normal;
			Activate();
			if (num)
			{
				FadeIn(WindowContent, 0.0, 380);
			}
		}
	}

	private void Minimize(object s, RoutedEventArgs e)
	{
		CancelCapture(restart: true);
		if (tray != null)
		{
			Hide();
		}
		else
		{
			WindowState = WindowState.Minimized;
		}
	}

	private void CloseApp(object s, RoutedEventArgs e)
	{
		Close();
	}

	private void CheckForUpdatesClick(object sender, RoutedEventArgs e)
	{
		if (!closing && !BuildFlavor.DesktopQA)
		{
			System.Windows.MessageBox.Show(this, "Installed version: " + UpdateService.Installed.ToString(3) + " — Closed Beta\n\nOvertime is distributed privately. Check the release announcements in your authorized distribution channel for newer builds.\n\nDownload the complete package and verify its SHA-256 checksum before installing. Back up your local settings and close Overtime before updating.\n\nNo automatic update check, download or installation is performed.", "Overtime / Private Updates", MessageBoxButton.OK, MessageBoxImage.Asterisk);
		}
	}
}
