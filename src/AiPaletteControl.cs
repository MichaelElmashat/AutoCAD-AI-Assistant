using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace CadAiAssistant
{
    public class AiPaletteControl : UserControl
    {
        // Obsidian Studio Pro Color Tokens (Matched to AutoCAD 2022 Dark Workspace)
        private static readonly Color BgCanvas = Color.FromRgb(17, 19, 24);
        private static readonly Color SurfaceHeader = Color.FromRgb(24, 27, 34);
        private static readonly Color SurfaceCard = Color.FromRgb(29, 33, 42);
        private static readonly Color SurfaceCode = Color.FromRgb(13, 16, 23);
        private static readonly Color SurfaceInput = Color.FromRgb(36, 41, 52);
        private static readonly Color BorderSubtle = Color.FromRgb(46, 52, 66);
        private static readonly Color AccentBlue = Color.FromRgb(37, 99, 235);
        private static readonly Color AccentIndigo = Color.FromRgb(79, 70, 229);
        private static readonly Color AccentCyan = Color.FromRgb(56, 189, 248);
        private static readonly Color AccentEmerald = Color.FromRgb(16, 185, 129);
        private static readonly Color AccentAmber = Color.FromRgb(245, 158, 11);
        private static readonly Color AccentRed = Color.FromRgb(239, 68, 68);
        private static readonly Color TextPrimary = Color.FromRgb(243, 244, 246);
        private static readonly Color TextMuted = Color.FromRgb(156, 163, 175);

        private Grid _mainGrid;
        private Border _setupPanel;
        private Grid _chatPanel;
        private StackPanel _messagesStack;
        private ScrollViewer _scrollViewer;

        // Header & Minimal Toolbar
        private ComboBox _langSelector;
        private TextBlock _statusText;
        private Button _newChatBtn;
        private Button _settingsBtn;
        private Border _officeToolbar;
        private Button _toolsMenuBtn;
        private Border _toolsDrawer;
        private Button _boqToolBtn;
        private Button _auditToolBtn;
        private Button _surveyToolBtn;
        private Button _macrosToolBtn;
        private Button _undoToolBtn;

        // Macros Drawer
        private Border _macrosDrawer;
        private StackPanel _macrosListStack;

        // Bottom Composer & Context
        private TextBox _inputBox;
        private TextBlock _inputPlaceholder;
        private TextBlock _contextStripText;
        private Button _codeBadgeBtn;
        private Button _attachImgBtn;
        private Border _attachmentChip;
        private TextBlock _attachmentChipText;
        private CheckBox _autoExecuteChk;
        private CheckBox _smartZoomChk;
        private Button _sendBtn;
        private TextBlock _developerFooterText;

        // Hero Welcome Card
        private Border _heroWelcomeCard;
        private DropShadowEffect _heroIconGlow;
        private TextBlock _heroTitleText;
        private TextBlock _heroAuthorText;
        private TextBlock _heroHintText;
        private TextBlock _heroSubHintText;
        private System.Windows.Threading.DispatcherTimer _heroAnimTimer;

        // Settings Controls
        private TextBlock _welcomeTitle;
        private TextBlock _welcomeDesc;
        private TextBlock _lblProvider;
        private ComboBox _providerSelector;
        private Button _getKeyBtn;
        private TextBlock _lblKey;
        private TextBox _apiKeyInput;
        private TextBlock _lblModel;
        private ComboBox _modelSelector;
        private TextBlock _lblOfficeHeading;
        private TextBlock _lblCodeProfile;
        private ComboBox _codeProfileSelector;
        private TextBlock _codeProfileSummary;
        private TextBlock _lblBlocksDir;
        private TextBox _blocksDirInput;
        private Button _browseBlocksBtn;
        private TextBlock _lblStandardNote;
        private TextBox _standardNoteInput;
        private Button _saveBtn;
        private Button _cancelSettingsBtn;

        // State
        private bool _isDrafting = false;
        private bool _suppressProviderSync = false;
        private bool _suppressCodeSync = false;
        private string _pendingImageBase64 = string.Empty;
        private string _pendingImageMime = string.Empty;
        private string _pendingImageName = string.Empty;
        private string _loadedHistoryDrawingKey = null;
        private readonly List<ChatMessage> _conversationHistory = new List<ChatMessage>();

        public bool IsEnglish => string.Equals(ConfigManager.Current.Language, "en", StringComparison.OrdinalIgnoreCase);

        public AiPaletteControl()
        {
            InitializeComponent();
            ApplyLanguageUI();
            RefreshViewState();
        }

        private void InitializeComponent()
        {
            this.Background = new SolidColorBrush(BgCanvas);
            this.FontFamily = new FontFamily("Segoe UI, -apple-system, BlinkMacSystemFont, Arial");
            this.FontSize = 12.5;
            this.Foreground = new SolidColorBrush(TextPrimary);

            _mainGrid = new Grid();
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = CreateHeader();
            Grid.SetRow(header, 0);
            _mainGrid.Children.Add(header);

            _setupPanel = CreateSetupPanel();
            Grid.SetRow(_setupPanel, 1);
            _mainGrid.Children.Add(_setupPanel);

            _chatPanel = CreateChatPanel();
            Grid.SetRow(_chatPanel, 1);
            _mainGrid.Children.Add(_chatPanel);

            var footer = CreateFooter();
            Grid.SetRow(footer, 2);
            _mainGrid.Children.Add(footer);

            this.Content = _mainGrid;
            this.Loaded += (s, e) =>
            {
                StartTypewriterAnimation();
                StartHeroWelcomeAnimation();
                RefreshContextBar();
            };
        }

        // ==========================================
        // 1. HEADER & FOOTER
        // ==========================================
        private Border CreateHeader()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(SurfaceHeader),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 8, 10, 8)
            };

            var dock = new DockPanel();

            var logoStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var badgeGradient = new LinearGradientBrush(AccentBlue, AccentIndigo, new Point(0, 0), new Point(1, 1));
            var badge = new Border
            {
                Background = badgeGradient,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 6, 0)
            };
            badge.Child = new TextBlock { Text = "AI", FontWeight = FontWeights.ExtraBold, FontSize = 11, Foreground = Brushes.White };
            logoStack.Children.Add(badge);

            logoStack.Children.Add(new TextBlock
            {
                Text = "CAD STUDIO",
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                Foreground = new SolidColorBrush(TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            });

            var proBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(35, 56, 189, 248)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(110, 56, 189, 248)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4, 1, 4, 1),
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            proBadge.Child = new TextBlock
            {
                Text = "PRO",
                FontSize = 9,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(AccentCyan)
            };
            logoStack.Children.Add(proBadge);

            DockPanel.SetDock(logoStack, Dock.Left);
            dock.Children.Add(logoStack);

            _settingsBtn = CreateIconButton("⚙️", "Settings / الإعدادات", (s, e) => ToggleSettings());
            DockPanel.SetDock(_settingsBtn, Dock.Right);
            dock.Children.Add(_settingsBtn);

            _newChatBtn = CreateIconButton("🧹", "New Chat / محادثة جديدة", (s, e) => ResetChatSession());
            DockPanel.SetDock(_newChatBtn, Dock.Right);
            dock.Children.Add(_newChatBtn);

            _langSelector = new ComboBox
            {
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = Brushes.Black,
                Height = 24,
                FontSize = 10.5,
                Margin = new Thickness(4, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _langSelector.Items.Add("🇸🇦 عربي");
            _langSelector.Items.Add("🇬🇧 EN");
            _langSelector.SelectedIndex = IsEnglish ? 1 : 0;
            _langSelector.SelectionChanged += (s, e) =>
            {
                string chosenLang = _langSelector.SelectedIndex == 1 ? "en" : "ar";
                ConfigManager.SaveLanguage(chosenLang);
                ApplyLanguageUI();
                RefreshViewState();
                RefreshContextBar();
            };
            DockPanel.SetDock(_langSelector, Dock.Right);
            dock.Children.Add(_langSelector);

            _statusText = new TextBlock
            {
                Text = "● Ready",
                Foreground = new SolidColorBrush(AccentEmerald),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 2, 0)
            };
            DockPanel.SetDock(_statusText, Dock.Right);
            dock.Children.Add(_statusText);

            border.Child = dock;
            return border;
        }

        private Button CreateIconButton(string symbol, string tip, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = symbol,
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(TextMuted),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(5, 2, 5, 2),
                FontSize = 13,
                ToolTip = tip,
                VerticalAlignment = VerticalAlignment.Center
            };
            btn.Click += onClick;
            return btn;
        }

        private Border CreateFooter()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(12, 14, 18)),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(12, 7, 12, 7),
                FlowDirection = FlowDirection.LeftToRight
            };

            _developerFooterText = new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Consolas, Segoe UI, Courier New"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentCyan),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };

            border.Child = _developerFooterText;
            return border;
        }

        public void StartTypewriterAnimation()
        {
            const string targetText = "Developed by Eng. Michael Elmashat";
            int currentIndex = 0;
            _developerFooterText.Text = "";

            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(45)
            };

            timer.Tick += (s, e) =>
            {
                if (currentIndex < targetText.Length)
                {
                    currentIndex++;
                    _developerFooterText.Text = targetText.Substring(0, currentIndex) + " ▌";
                }
                else
                {
                    _developerFooterText.Text = "⚡ " + targetText;
                    timer.Stop();
                }
            };

            timer.Start();
        }

        // ==========================================
        // 2. MINIMAL OFFICE TOOLBAR & COLLAPSIBLE DRAWERS
        // ==========================================
        private Border CreateOfficeToolbar()
        {
            var bar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(20, 23, 30)),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(8, 5, 8, 5)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _toolsMenuBtn = CreateToolbarButton("🧰 Office Tools ▾", "BOQ, QA/QC Audit, Survey CSV & Saved Macros", AccentCyan, (s, e) => ToggleToolsDrawer());
            Grid.SetColumn(_toolsMenuBtn, 0);
            grid.Children.Add(_toolsMenuBtn);

            _undoToolBtn = CreateToolbarButton("↩️ Undo", "1-Click Undo Last AI Action", Color.FromRgb(248, 113, 113), (s, e) => RunOneClickUndo());
            _undoToolBtn.Padding = new Thickness(12, 4, 12, 4);
            Grid.SetColumn(_undoToolBtn, 1);
            grid.Children.Add(_undoToolBtn);

            bar.Child = grid;
            return bar;
        }

        private Border CreateToolsDrawer()
        {
            var drawer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(22, 26, 34)),
                BorderBrush = new SolidColorBrush(AccentBlue),
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                Padding = new Thickness(8, 6, 8, 6),
                Visibility = Visibility.Collapsed
            };

            var grid = new Grid();
            for (int i = 0; i < 4; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            _boqToolBtn = CreateToolbarButton("📊 BOQ", "BOQ & Excel Export", AccentCyan, (s, e) => { CloseToolsDrawer(); ShowBoqActionsCard(); });
            Grid.SetColumn(_boqToolBtn, 0);
            grid.Children.Add(_boqToolBtn);

            _auditToolBtn = CreateToolbarButton("🔍 Audit", "QA/QC Drawing Audit", AccentEmerald, (s, e) => { CloseToolsDrawer(); RunDrawingAudit(); });
            Grid.SetColumn(_auditToolBtn, 1);
            grid.Children.Add(_auditToolBtn);

            _surveyToolBtn = CreateToolbarButton("📍 Survey", "Survey CSV & Alignments", Color.FromRgb(168, 85, 247), (s, e) => { CloseToolsDrawer(); ShowCivilSurveyCard(); });
            Grid.SetColumn(_surveyToolBtn, 2);
            grid.Children.Add(_surveyToolBtn);

            _macrosToolBtn = CreateToolbarButton("⚡ Macros", "Saved AutoLISP Macros", AccentAmber, (s, e) => { CloseToolsDrawer(); ToggleMacrosDrawer(); });
            Grid.SetColumn(_macrosToolBtn, 3);
            grid.Children.Add(_macrosToolBtn);

            drawer.Child = grid;
            return drawer;
        }

        private void CloseToolsDrawer()
        {
            if (_toolsDrawer != null) _toolsDrawer.Visibility = Visibility.Collapsed;
            UpdateToolsToggleLabel();
        }

        private void ToggleToolsDrawer()
        {
            if (_toolsDrawer == null) return;
            bool opening = _toolsDrawer.Visibility != Visibility.Visible;
            if (opening && _macrosDrawer != null) _macrosDrawer.Visibility = Visibility.Collapsed;
            _toolsDrawer.Visibility = opening ? Visibility.Visible : Visibility.Collapsed;
            UpdateToolsToggleLabel();
        }

        private void UpdateToolsToggleLabel()
        {
            if (_toolsMenuBtn == null) return;
            bool open = _toolsDrawer != null && _toolsDrawer.Visibility == Visibility.Visible;
            string arrow = open ? "▴" : "▾";
            _toolsMenuBtn.Content = IsEnglish
                ? "🧰 Office Tools " + arrow
                : "🧰 أدوات المكتب " + arrow;
        }

        private Button CreateToolbarButton(string label, string tip, Color accent, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = label,
                ToolTip = tip,
                Background = new SolidColorBrush(SurfaceCard),
                Foreground = new SolidColorBrush(TextPrimary),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2, 0, 2, 0),
                Padding = new Thickness(4, 4, 4, 4),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.MouseEnter += (s, e) => btn.BorderBrush = new SolidColorBrush(accent);
            btn.MouseLeave += (s, e) => btn.BorderBrush = new SolidColorBrush(BorderSubtle);
            btn.Click += onClick;
            return btn;
        }

        private Border CreateMacrosDrawer()
        {
            var drawer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(22, 26, 34)),
                BorderBrush = new SolidColorBrush(AccentAmber),
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                Padding = new Thickness(10, 8, 10, 8),
                Visibility = Visibility.Collapsed
            };

            var outer = new StackPanel();
            var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            headerDock.Children.Add(new TextBlock
            {
                Text = "⚡ Office Macros Library (.lsp)",
                Foreground = new SolidColorBrush(AccentAmber),
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            });

            var openFolderBtn = CreateMiniPillButton("📁", SurfaceCard, TextMuted, (s, e) =>
            {
            try
            {
                if (!Directory.Exists(ConfigManager.MacrosDir)) Directory.CreateDirectory(ConfigManager.MacrosDir);
                OpenShellTarget(ConfigManager.MacrosDir);
            }
            catch { }
            });
            DockPanel.SetDock(openFolderBtn, Dock.Right);
            headerDock.Children.Add(openFolderBtn);

            var closeBtn = CreateMiniPillButton("✕", SurfaceCard, TextMuted, (s, e) => drawer.Visibility = Visibility.Collapsed);
            DockPanel.SetDock(closeBtn, Dock.Right);
            headerDock.Children.Add(closeBtn);

            outer.Children.Add(headerDock);

            _macrosListStack = new StackPanel();
            var macroScroll = new ScrollViewer
            {
                Content = _macrosListStack,
                MaxHeight = 140,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            outer.Children.Add(macroScroll);
            drawer.Child = outer;
            return drawer;
        }

        private void ToggleMacrosDrawer()
        {
            if (_macrosDrawer.Visibility == Visibility.Visible)
            {
                _macrosDrawer.Visibility = Visibility.Collapsed;
            }
            else
            {
                RefreshMacrosDrawer();
                _macrosDrawer.Visibility = Visibility.Visible;
            }
        }

        private void RefreshMacrosDrawer()
        {
            if (_macrosListStack == null) return;
            _macrosListStack.Children.Clear();

            var macros = OfficeTools.ListMacros();
            if (macros.Count == 0)
            {
                _macrosListStack.Children.Add(new TextBlock
                {
                    Text = IsEnglish
                        ? "No saved macros yet. Click '💾 Save' on any AI AutoLISP script below!"
                        : "لا توجد ماكروز محفوظة بعد. اضغط '💾 حفظ' على أي كود ينشئه الذكاء الاصطناعي!",
                    Foreground = new SolidColorBrush(TextMuted),
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 4)
                });
                return;
            }

            foreach (var m in macros)
            {
                var rowBorder = new Border
                {
                    Background = new SolidColorBrush(SurfaceCard),
                    BorderBrush = new SolidColorBrush(BorderSubtle),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 0, 4)
                };

                var rowDock = new DockPanel();
                string macroPath = m.FilePath;
                string macroCode = m.Code;
                string macroName = m.Name;

                var delBtn = CreateMiniPillButton("🗑", SurfaceInput, AccentRed, (s, e) =>
                {
                    OfficeTools.DeleteMacro(macroPath);
                    RefreshMacrosDrawer();
                });
                DockPanel.SetDock(delBtn, Dock.Right);
                rowDock.Children.Add(delBtn);

                var runBtn = CreateMiniPillButton("▶ Run", AccentEmerald, Colors.White, (s, e) =>
                {
                    ExecuteCodeInCad(macroCode);
                    AddSystemMessage((IsEnglish ? "▶ Macro executed: " : "▶ تم تشغيل الماكرو: ") + macroName);
                });
                DockPanel.SetDock(runBtn, Dock.Right);
                rowDock.Children.Add(runBtn);

                rowDock.Children.Add(new TextBlock
                {
                    Text = "📄 " + macroName,
                    Foreground = new SolidColorBrush(TextPrimary),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                rowBorder.Child = rowDock;
                _macrosListStack.Children.Add(rowBorder);
            }
        }

        // ==========================================
        // 3. OFFICE ACTIONS (BOQ, AUDIT, UNDO)
        // ==========================================
        private void ShowBoqActionsCard()
        {
            bool isEn = IsEnglish;
            Dictionary<string, int> blocks;
            Dictionary<string, double> lengths;
            string units, dwgName, err;

            var ctx = CadInspector.GetCurrentContext();
            bool selectedOnly = ctx.SelectedCount > 0;

            if (!OfficeTools.CollectBoqData(selectedOnly, out blocks, out lengths, out units, out dwgName, out err))
            {
                AddSystemMessage((isEn ? "BOQ Error: " : "خطأ الحصر: ") + err);
                return;
            }

            string scopeText = selectedOnly
                ? (isEn ? string.Format("Selected Scope ({0} entities)", ctx.SelectedCount) : string.Format("نطاق العناصر المحددة ({0} عنصر)", ctx.SelectedCount))
                : (isEn ? "Full ModelSpace" : "كامل اللوحة (ModelSpace)");

            string summary = isEn
                ? string.Format("📊 BOQ Takeoff Ready — {0}\n• Scope: {1}\n• Block Types Found: {2}\n• Measured Layers (Linear): {3}", dwgName, scopeText, blocks.Count, lengths.Count)
                : string.Format("📊 حصر الكميات جاهز — {0}\n• النطاق: {1}\n• أنواع البلوكات: {2}\n• طبقات الأطوال المقاسة: {3}", dwgName, scopeText, blocks.Count, lengths.Count);

            var actions = new List<KeyValuePair<string, Action>>();
            actions.Add(new KeyValuePair<string, Action>(isEn ? "📥 Export Excel (CSV)" : "📥 تصدير لإكسل (CSV)", () =>
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Title = isEn ? "Save BOQ CSV for Excel" : "حفظ جدول الكميات بصيغة CSV",
                    Filter = "CSV (Excel)|*.csv",
                    FileName = Path.GetFileNameWithoutExtension(dwgName) + "_BOQ.csv"
                };
                if (dlg.ShowDialog() == true)
                {
                    int rows;
                    string expErr;
                    if (OfficeTools.ExportBoqToCsv(dlg.FileName, selectedOnly, out rows, out expErr))
                    {
                        AddSystemMessage(isEn
                            ? string.Format("✅ Exported {0} BOQ rows to {1}", rows, Path.GetFileName(dlg.FileName))
                            : string.Format("✅ تم تصدير {0} بنود إلى ملف {1}", rows, Path.GetFileName(dlg.FileName)));
                        OpenShellTarget(dlg.FileName);
                    }
                    else
                    {
                        AddSystemMessage("❌ " + expErr);
                    }
                }
            }));

            actions.Add(new KeyValuePair<string, Action>(isEn ? "📐 Insert CAD Table" : "📐 رسم جدول بأوتوكاد", () =>
            {
                int rows;
                string tblErr;
                if (OfficeTools.InsertNativeBoqTableInCad(selectedOnly, out rows, out tblErr))
                {
                    AddSystemMessage(isEn
                        ? string.Format("✅ Native AutoCAD Table inserted ({0} rows).", rows)
                        : string.Format("✅ تم إدراج جدول كميات أوتوكاد أصلي ({0} صفوف).", rows));
                }
                else
                {
                    AddSystemMessage("⚠️ " + tblErr);
                }
            }));

            actions.Add(new KeyValuePair<string, Action>(isEn ? "🏠 Finishes CSV" : "🏠 إكسل التشطيبات", () => RunFinishesExport(isEn, dwgName)));
            actions.Add(new KeyValuePair<string, Action>(isEn ? "🧱 Finishes Table" : "🧱 جدول تشطيبات", () => RunFinishesCadTable(isEn)));
            actions.Add(new KeyValuePair<string, Action>(isEn ? "🔢 Auto-Number & Schedule" : "🔢 ترقيم وجدول الأبواب/الأعمدة", () => RunAutoNumberSchedule(isEn)));

            AddOfficeActionCard(summary, AccentCyan, actions);
        }

        private void RunFinishesExport(bool isEn, string dwgName)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = isEn ? "Save Room Finishes Schedule (CSV)" : "حفظ جدول مساحات وتشطيبات الغرف (CSV)",
                Filter = "CSV (Excel)|*.csv",
                FileName = Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(dwgName) ? "Project" : dwgName) + "_Finishes.csv"
            };
            if (dlg.ShowDialog() == true)
            {
                int count;
                double areaM2;
                string err;
                if (ProEngineeringTools.ExportFinishesCsv(dlg.FileName, out count, out areaM2, out err))
                {
                    AddSystemMessage(isEn
                        ? string.Format("✅ Exported {0} rooms ({1:F2} m²) finishes schedule to {2}", count, areaM2, Path.GetFileName(dlg.FileName))
                        : string.Format("✅ تم تصدير تشطيبات {0} غرف (بإجمالي {1:F2} م²) إلى {2}", count, areaM2, Path.GetFileName(dlg.FileName)));
                    OpenShellTarget(dlg.FileName);
                }
                else
                {
                    AddSystemMessage("⚠️ " + err);
                }
            }
        }

        private void RunFinishesCadTable(bool isEn)
        {
            int count;
            string err;
            if (ProEngineeringTools.InsertFinishesTableInCad(out count, out err))
            {
                AddSystemMessage(isEn
                    ? string.Format("✅ Inserted Room Area & Finishes CAD Table ({0} rooms).", count)
                    : string.Format("✅ تم إدراج جدول مساحات وتشطيبات الغرف داخل أوتوكاد ({0} غرف).", count));
            }
            else
            {
                AddSystemMessage("⚠️ " + err);
            }
        }

        private void RunAutoNumberSchedule(bool isEn)
        {
            int doors, cols;
            string err;
            if (ProEngineeringTools.AutoNumberAndScheduleInCad(out doors, out cols, out err))
            {
                AddSystemMessage(isEn
                    ? string.Format("✅ Auto-numbered {0} doors & {1} columns + generated CAD Schedule Table.", doors, cols)
                    : string.Format("✅ تم ترقيم {0} باب و{1} عمود وإدراج جدول المواصفات بأوتوكاد.", doors, cols));
                RefreshContextBar();
            }
            else
            {
                AddSystemMessage("⚠️ " + err);
            }
        }

        private void RunCreatePrintSheet(string paperSize, bool isEn)
        {
            string layoutName, err;
            if (ProEngineeringTools.CreatePrintLayoutInCad(paperSize, out layoutName, out err))
            {
                AddSystemMessage(isEn
                    ? string.Format("🖨️ Created Paper Space sheet '{0}' ({1} + Title Block + Scaled Viewport).", layoutName, paperSize)
                    : string.Format("🖨️ تم تجهيز لوحة الطباعة '{0}' (مقاس {1} + الخرطوشة + Viewport مضبوط).", layoutName, paperSize));
            }
            else
            {
                AddSystemMessage("⚠️ " + err);
            }
        }

        private void RunDrawingAudit()
        {
            bool isEn = IsEnglish;
            string err;
            var report = OfficeTools.RunQaQcAudit(out err);
            if (!string.IsNullOrEmpty(err))
            {
                AddSystemMessage((isEn ? "Audit Error: " : "خطأ الفحص: ") + err);
                return;
            }

            string text = OfficeTools.FormatAuditReport(report, isEn);
            var actions = new List<KeyValuePair<string, Action>>();
            if (report.HasFixableIssues)
            {
                actions.Add(new KeyValuePair<string, Action>(isEn ? "🔧 Auto-Fix & Purge" : "🔧 إصلاح وتنظيف تلقائي", () =>
                {
                    string fixSummary;
                    OfficeTools.AutoFixAuditIssues(isEn, out fixSummary);
                    AddSystemMessage(fixSummary);
                    RefreshContextBar();
                }));
            }

            bool hasWarnings = report.HasFixableIssues || report.CodeWarnings.Count > 0 || report.ClashWarnings.Count > 0;
            AddOfficeActionCard(text, hasWarnings ? AccentAmber : AccentEmerald, actions);
        }

        private void RunOneClickUndo()
        {
            string err;
            if (CadExecutor.UndoLastAiAction(out err))
            {
                _statusText.Text = IsEnglish ? "↩️ Undone" : "↩️ تم التراجع";
                AddSystemMessage(IsEnglish ? "↩️ Last AI CAD batch undone in 1 step." : "↩️ تم التراجع عن آخر رسمة للذكاء الاصطناعي بخطوة واحدة.");
                RefreshContextBar();
            }
            else
            {
                AddSystemMessage("⚠️ " + err);
            }
        }

        private void ShowCivilSurveyCard()
        {
            bool isEn = IsEnglish;
            string msg = isEn
                ? "📍 Civil & Survey Engineering Tools (AutoCAD / Civil 3D)\n• Plot Total Station / GPS points directly from CSV/TXT (P, E, N, Z, Desc) with 0 API tokens.\n• Generate horizontal road alignments, longitudinal profiles, and manhole slopes via AI."
                : "📍 أدوات الهندسة المدنية والمساحة (AutoCAD / Civil 3D)\n• استيراد نقاط التوتال ستيشن والـ GPS من ملفات CSV/TXT (P, E, N, Z, Desc) فوراً بدون API.\n• توليد مسارات الطرق (Alignments)، البروفايلات الطولية، وغرف الصرف عبر الشات.";

            var actions = new List<KeyValuePair<string, Action>>();
            actions.Add(new KeyValuePair<string, Action>(isEn ? "📥 Import Survey CSV" : "📥 استيراد نقاط مساحية CSV", () =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Title = isEn ? "Select Survey CSV / TXT (Point, Easting, Northing, Z, Desc)" : "اختر ملف النقاط المساحية (CSV / TXT)",
                    Filter = "Survey Files (*.csv;*.txt)|*.csv;*.txt"
                };
                if (dlg.ShowDialog() == true)
                {
                    int cnt;
                    string err;
                    if (OfficeTools.ImportSurveyCsvInCad(dlg.FileName, 0.40, out cnt, out err))
                    {
                        AddSystemMessage(isEn
                            ? string.Format("✅ Imported {0} survey points onto layer C-TOPO-SURV.", cnt)
                            : string.Format("✅ تم إسقاط {0} نقطة مساحية بمناسيبها على طبقة C-TOPO-SURV.", cnt));
                        RefreshContextBar();
                    }
                    else
                    {
                        AddSystemMessage("❌ " + err);
                    }
                }
            }));

            actions.Add(new KeyValuePair<string, Action>(isEn ? "🛣️ Road Alignment + Profile" : "🛣️ مسار طريق + بروفايل", () =>
            {
                if (_inputBox != null)
                {
                    _inputBox.Text = isEn
                        ? "Draw a 120m horizontal road centerline alignment with 20m stationing ticks (0+000 to 0+120), 3 stormwater manholes (MH-1 to MH-3) with GL/IL depths, and a longitudinal profile grid below."
                        : "ارسم محور طريق طولي بطول 120م مع ترقيم المحطات كل 20م (0+000 إلى 0+120)، و3 مطابق صرف صحي (MH-1..MH-3) بالمناسيب GL/IL، وشبكة البروفايل الطولي أسفله.";
                    _inputBox.Focus();
                    _inputBox.CaretIndex = _inputBox.Text.Length;
                }
            }));

            actions.Add(new KeyValuePair<string, Action>(isEn ? "🖨️ Auto Sheet A3" : "🖨️ لوحة طباعة A3", () => RunCreatePrintSheet("A3", isEn)));
            actions.Add(new KeyValuePair<string, Action>(isEn ? "📐 Auto Sheet A1" : "📐 لوحة طباعة A1", () => RunCreatePrintSheet("A1", isEn)));

            AddOfficeActionCard(msg, Color.FromRgb(168, 85, 247), actions);
        }

        private void AddOfficeActionCard(string bodyText, Color accent, List<KeyValuePair<string, Action>> actions)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(SurfaceCard),
                BorderBrush = new SolidColorBrush(accent),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(4, 6, 12, 6)
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = bodyText,
                Foreground = new SolidColorBrush(TextPrimary),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 11.5,
                LineHeight = 17
            });

            if (actions != null && actions.Count > 0)
            {
                var btnPanel = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
                foreach (var act in actions)
                {
                    var handler = act.Value;
                    var b = CreateMiniPillButton(act.Key, accent, Colors.White, (s, e) => handler?.Invoke());
                    b.Padding = new Thickness(10, 5, 10, 5);
                    b.Margin = new Thickness(0, 0, 6, 4);
                    btnPanel.Children.Add(b);
                }
                stack.Children.Add(btnPanel);
            }

            card.Child = stack;
            _messagesStack.Children.Add(card);
            _scrollViewer.ScrollToEnd();
        }

        // ==========================================
        // 4. ANIMATED HERO WELCOME CARD (CLEAN STUDIO PROMPT ENTRY)
        // ==========================================
        private Border CreateHeroWelcomeCard()
        {
            var slideTransform = new TranslateTransform(0, 0);
            var heroBorder = new Border
            {
                Background = new LinearGradientBrush(
                    Color.FromRgb(23, 27, 38),
                    Color.FromRgb(14, 17, 24),
                    new Point(0, 0),
                    new Point(1, 1)),
                BorderBrush = new LinearGradientBrush(AccentBlue, AccentCyan, new Point(0, 0), new Point(1, 1)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(18, 24, 18, 22),
                Margin = new Thickness(4, 24, 4, 16),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Opacity = 1.0,
                RenderTransform = slideTransform,
                Effect = new DropShadowEffect
                {
                    Color = AccentBlue,
                    BlurRadius = 20,
                    ShadowDepth = 0,
                    Opacity = 0.28
                }
            };

            var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            // Double concentric glowing emblem
            var outerHalo = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(32),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, AccentCyan.R, AccentCyan.G, AccentCyan.B)),
                BorderThickness = new Thickness(1.2),
                Background = new SolidColorBrush(Color.FromArgb(18, AccentBlue.R, AccentBlue.G, AccentBlue.B)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };

            _heroIconGlow = new DropShadowEffect
            {
                Color = Color.FromRgb(99, 102, 241),
                BlurRadius = 18,
                ShadowDepth = 0,
                Opacity = 0.55
            };

            var iconBadge = new Border
            {
                Width = 50,
                Height = 50,
                CornerRadius = new CornerRadius(25),
                Background = new LinearGradientBrush(AccentBlue, Color.FromRgb(124, 58, 237), new Point(0, 0), new Point(1, 1)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = _heroIconGlow
            };
            iconBadge.Child = new TextBlock
            {
                Text = "⚡",
                FontSize = 23,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            outerHalo.Child = iconBadge;
            stack.Children.Add(outerHalo);

            // Studio Pill Tag (non-clickable decorative badge)
            var studioPill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(26, AccentCyan.R, AccentCyan.G, AccentCyan.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(80, AccentCyan.R, AccentCyan.G, AccentCyan.B)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 3, 10, 3),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 10)
            };
            studioPill.Child = new TextBlock
            {
                Text = "CAD AI STUDIO PRO",
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentCyan),
                TextAlignment = TextAlignment.Center
            };
            stack.Children.Add(studioPill);

            _heroTitleText = new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Segoe UI, -apple-system, Arial"),
                FontSize = 15.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(_heroTitleText);

            _heroAuthorText = new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Consolas, Segoe UI, sans-serif"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentCyan),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 14)
            };
            stack.Children.Add(_heroAuthorText);

            // Subtle hairline divider
            var divider = new Border
            {
                Height = 1,
                Margin = new Thickness(16, 0, 16, 12),
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0.5),
                    EndPoint = new Point(1, 0.5),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop(Colors.Transparent, 0.0),
                        new GradientStop(Color.FromArgb(110, AccentCyan.R, AccentCyan.G, AccentCyan.B), 0.5),
                        new GradientStop(Colors.Transparent, 1.0)
                    }
                }
            };
            stack.Children.Add(divider);

            _heroHintText = new TextBlock
            {
                Text = IsEnglish
                    ? "Type your engineering prompt below to start drafting in AutoCAD."
                    : "اكتب طلبك الهندسي في الصندوق بالأسفل للبدء مباشرة داخل أوتوكاد.",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(TextPrimary),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(_heroHintText);

            _heroSubHintText = new TextBlock
            {
                Text = IsEnglish
                    ? "Architectural  •  Electrical MEP  •  Civil & Structural  •  Sketch Vision"
                    : "معماري  •  كهرباء وميكانيكا  •  مدني وإنشائي  •  تحليل الاسكتشات والصور",
                FontSize = 10.5,
                Foreground = new SolidColorBrush(TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            stack.Children.Add(_heroSubHintText);

            heroBorder.Child = stack;
            return heroBorder;
        }

        public void StartHeroWelcomeAnimation()
        {
            if (_heroTitleText == null || _heroAuthorText == null) return;

            if (_heroAnimTimer != null)
            {
                _heroAnimTimer.Stop();
            }

            // Smooth entrance fade-in + slide-up & gentle breathing glow on icon
            if (_heroWelcomeCard != null)
            {
                var fadeAnim = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(480))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                _heroWelcomeCard.BeginAnimation(UIElement.OpacityProperty, fadeAnim);

                if (_heroWelcomeCard.RenderTransform is TranslateTransform tt)
                {
                    var slideAnim = new DoubleAnimation(10.0, 0.0, TimeSpan.FromMilliseconds(480))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    tt.BeginAnimation(TranslateTransform.YProperty, slideAnim);
                }
            }

            if (_heroIconGlow != null)
            {
                var pulseAnim = new DoubleAnimation(0.35, 0.85, TimeSpan.FromSeconds(1.8))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                _heroIconGlow.BeginAnimation(DropShadowEffect.OpacityProperty, pulseAnim);
            }

            const string titleText = "Welcome to Integrated CAD AI Chat Bot";
            const string authorText = "Developed by Eng. Michael Elmashat";

            _heroTitleText.Text = "";
            _heroAuthorText.Text = "";

            int titleIdx = 0;
            int authorIdx = 0;

            _heroAnimTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(28)
            };

            _heroAnimTimer.Tick += (s, e) =>
            {
                if (titleIdx < titleText.Length)
                {
                    titleIdx++;
                    _heroTitleText.Text = titleText.Substring(0, titleIdx) + " ▌";
                }
                else if (titleIdx == titleText.Length)
                {
                    _heroTitleText.Text = titleText;
                    titleIdx++;
                }
                else if (authorIdx < authorText.Length)
                {
                    authorIdx++;
                    _heroAuthorText.Text = authorText.Substring(0, authorIdx) + " ▌";
                }
                else
                {
                    _heroAuthorText.Text = "⚡ " + authorText;
                    _heroAnimTimer.Stop();
                }
            };

            _heroAnimTimer.Start();
        }

        // ==========================================
        // 5. SETTINGS PANEL (OPENROUTER + OFFICE STANDARDS)
        // ==========================================
        private Border CreateSetupPanel()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(BgCanvas),
                Padding = new Thickness(14, 10, 14, 10)
            };

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            var rootStack = new StackPanel { Margin = new Thickness(2) };

            var iconBox = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 8)
            };
            iconBox.Child = new TextBlock
            {
                Text = "⚙️",
                FontSize = 20,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            rootStack.Children.Add(iconBox);

            _welcomeTitle = new TextBlock
            {
                Text = "CAD AI STUDIO PRO Setup",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextPrimary),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            };
            rootStack.Children.Add(_welcomeTitle);

            _welcomeDesc = new TextBlock
            {
                Text = "Get a free OpenRouter key to use free AI models, or enter Gemini / OpenAI.",
                Foreground = new SolidColorBrush(TextMuted),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 0, 12)
            };
            rootStack.Children.Add(_welcomeDesc);

            // Card 1: AI Provider & Key
            var aiCard = new Border
            {
                Background = new SolidColorBrush(SurfaceCard),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var aiStack = new StackPanel();

            _lblProvider = CreateFieldLabel("AI Provider:");
            aiStack.Children.Add(_lblProvider);

            _providerSelector = new ComboBox
            {
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = Brushes.Black,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 10)
            };
            _providerSelector.Items.Add("OpenRouter (Free Models - Recommended)");
            _providerSelector.Items.Add("Google Gemini (Free Tier Key)");
            _providerSelector.Items.Add("OpenAI (Paid Key)");
            _providerSelector.SelectedIndex = 0;
            _providerSelector.SelectionChanged += (s, e) =>
            {
                if (_suppressProviderSync) return;
                UpdateGetKeyButtonText();
                PopulateModelSelectorForProvider(GetSelectedProvider(), null);
            };
            aiStack.Children.Add(_providerSelector);

            _getKeyBtn = new Button
            {
                Content = "🌐 Get Free Key (OpenRouter.ai)",
                Background = new SolidColorBrush(AccentBlue),
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Height = 34,
                Cursor = System.Windows.Input.Cursors.Hand,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 10)
            };
            _getKeyBtn.Click += (s, e) =>
            {
                string prov = GetSelectedProvider();
                string url = prov == "Gemini"
                    ? "https://aistudio.google.com/app/apikey"
                    : (prov == "OpenAI" ? "https://platform.openai.com/api-keys" : "https://openrouter.ai/keys");
                OpenShellTarget(url);
            };
            aiStack.Children.Add(_getKeyBtn);

            _lblKey = CreateFieldLabel("API Key:");
            aiStack.Children.Add(_lblKey);

            _apiKeyInput = CreateStyledInputBox(32);
            _apiKeyInput.Margin = new Thickness(0, 0, 0, 10);
            _apiKeyInput.TextChanged += (s, e) =>
            {
                if (_suppressProviderSync) return;
                string txt = (_apiKeyInput.Text ?? string.Empty).Trim();
                if (txt.Length < 4) return;

                string detected = null;
                if (txt.StartsWith("sk-or-", StringComparison.OrdinalIgnoreCase)) detected = "OpenRouter";
                else if (txt.StartsWith("AIza", StringComparison.OrdinalIgnoreCase) || txt.StartsWith("AQ.", StringComparison.OrdinalIgnoreCase)) detected = "Gemini";
                else if (txt.StartsWith("sk-", StringComparison.OrdinalIgnoreCase)) detected = "OpenAI";

                if (detected != null && detected != GetSelectedProvider())
                {
                    _suppressProviderSync = true;
                    SetProviderSelector(detected);
                    _suppressProviderSync = false;
                    UpdateGetKeyButtonText();
                    PopulateModelSelectorForProvider(detected, null);
                }
            };
            aiStack.Children.Add(_apiKeyInput);

            _lblModel = CreateFieldLabel("AI Engine / Model:");
            aiStack.Children.Add(_lblModel);

            _modelSelector = new ComboBox
            {
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = Brushes.Black,
                Height = 30
            };
            PopulateModelSelectorForProvider("OpenRouter", "openrouter/free");
            aiStack.Children.Add(_modelSelector);

            aiCard.Child = aiStack;
            rootStack.Children.Add(aiCard);

            // Card 2: Design Office Standards & Blocks
            var officeCard = new Border
            {
                Background = new SolidColorBrush(SurfaceCard),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            var officeStack = new StackPanel();

            _lblOfficeHeading = new TextBlock
            {
                Text = "🏢 Design Office Standards (Optional)",
                Foreground = new SolidColorBrush(AccentCyan),
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 8)
            };
            officeStack.Children.Add(_lblOfficeHeading);

            _lblCodeProfile = CreateFieldLabel("🏛️ Building Code Profile (Country / Standard):");
            officeStack.Children.Add(_lblCodeProfile);

            _codeProfileSelector = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 4),
                Height = 30
            };
            _codeProfileSelector.SelectionChanged += (s, e) =>
            {
                if (_suppressCodeSync) return;
                UpdateCodeProfileSummary();
            };
            officeStack.Children.Add(_codeProfileSelector);

            _codeProfileSummary = new TextBlock
            {
                Foreground = new SolidColorBrush(TextMuted),
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            officeStack.Children.Add(_codeProfileSummary);
            PopulateCodeProfileSelector(ConfigManager.Current?.BuildingCodeProfile);

            _lblBlocksDir = CreateFieldLabel("Office DWG Blocks Folder:");
            officeStack.Children.Add(_lblBlocksDir);

            var blocksGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            blocksGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            blocksGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _blocksDirInput = CreateStyledInputBox(30);
            _blocksDirInput.Text = ConfigManager.Current.OfficeBlocksPath ?? string.Empty;
            Grid.SetColumn(_blocksDirInput, 0);
            blocksGrid.Children.Add(_blocksDirInput);

            _browseBlocksBtn = new Button
            {
                Content = "📁",
                ToolTip = "Browse Office Blocks Folder",
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 0, 10, 0),
                Height = 30,
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            _browseBlocksBtn.Click += (s, e) =>
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.Description = "Select Office CAD Blocks Folder (.dwg)";
                    if (Directory.Exists(_blocksDirInput.Text)) dlg.SelectedPath = _blocksDirInput.Text;
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        _blocksDirInput.Text = dlg.SelectedPath;
                    }
                }
            };
            Grid.SetColumn(_browseBlocksBtn, 1);
            blocksGrid.Children.Add(_browseBlocksBtn);
            officeStack.Children.Add(blocksGrid);

            _lblStandardNote = CreateFieldLabel("Office CAD Standard Rules:");
            officeStack.Children.Add(_lblStandardNote);

            _standardNoteInput = CreateStyledInputBox(48);
            _standardNoteInput.AcceptsReturn = true;
            _standardNoteInput.TextWrapping = TextWrapping.Wrap;
            _standardNoteInput.Text = ConfigManager.Current.OfficeStandardNote ?? string.Empty;
            officeStack.Children.Add(_standardNoteInput);

            officeCard.Child = officeStack;
            rootStack.Children.Add(officeCard);

            // Save & Cancel row
            var actionGrid = new Grid();
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _saveBtn = new Button
            {
                Content = "💾 Save & Activate",
                Background = new SolidColorBrush(AccentEmerald),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Height = 38,
                Cursor = System.Windows.Input.Cursors.Hand,
                BorderThickness = new Thickness(0)
            };
            _saveBtn.Click += SaveSettings_Click;
            Grid.SetColumn(_saveBtn, 0);
            actionGrid.Children.Add(_saveBtn);

            _cancelSettingsBtn = new Button
            {
                Content = "← Back",
                Background = new SolidColorBrush(SurfaceCard),
                Foreground = new SolidColorBrush(TextMuted),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                FontWeight = FontWeights.SemiBold,
                Height = 38,
                Padding = new Thickness(14, 0, 14, 0),
                Margin = new Thickness(8, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Visibility = ConfigManager.HasValidKey() ? Visibility.Visible : Visibility.Collapsed
            };
            _cancelSettingsBtn.Click += (s, e) => RefreshViewState();
            Grid.SetColumn(_cancelSettingsBtn, 1);
            actionGrid.Children.Add(_cancelSettingsBtn);

            rootStack.Children.Add(actionGrid);

            scroll.Content = rootStack;
            border.Child = scroll;
            return border;
        }

        private TextBlock CreateFieldLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(TextPrimary),
                FontWeight = FontWeights.SemiBold,
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 0, 4)
            };
        }

        private TextBox CreateStyledInputBox(double height)
        {
            return new TextBox
            {
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                Height = height,
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 11.5
            };
        }

        private string GetSelectedProvider()
        {
            if (_providerSelector == null) return "OpenRouter";
            if (_providerSelector.SelectedIndex == 1) return "Gemini";
            if (_providerSelector.SelectedIndex == 2) return "OpenAI";
            return "OpenRouter";
        }

        private void SetProviderSelector(string provider)
        {
            if (_providerSelector == null) return;
            if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase)) _providerSelector.SelectedIndex = 1;
            else if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase)) _providerSelector.SelectedIndex = 2;
            else _providerSelector.SelectedIndex = 0;
        }

        private void PopulateModelSelectorForProvider(string provider, string preferredModel)
        {
            if (_modelSelector == null) return;
            _modelSelector.Items.Clear();

            if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase))
            {
                _modelSelector.Items.Add("Auto (Recommended: gemini-flash-lite-latest)");
                _modelSelector.Items.Add("gemini-3-flash-preview");
                _modelSelector.Items.Add("gemini-flash-lite-latest");
            }
            else if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
            {
                _modelSelector.Items.Add("gpt-4o-mini");
                _modelSelector.Items.Add("gpt-4o");
            }
            else
            {
                _modelSelector.Items.Add("Auto Free Router (openrouter/free)");
                _modelSelector.Items.Add("nvidia/nemotron-3.5-lightning:free");
                _modelSelector.Items.Add("google/gemma-4-31b-it:free");
                _modelSelector.Items.Add("nvidia/nemotron-3-ultra-550b-a55b:free");
                _modelSelector.Items.Add("meta/muse-ember-1.1:free");
            }

            _modelSelector.SelectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(preferredModel))
            {
                for (int i = 0; i < _modelSelector.Items.Count; i++)
                {
                    string itemStr = _modelSelector.Items[i]?.ToString() ?? string.Empty;
                    if (itemStr.IndexOf(preferredModel, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _modelSelector.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        private string GetSelectedModelId()
        {
            string prov = GetSelectedProvider();
            string raw = _modelSelector?.SelectedItem?.ToString() ?? string.Empty;

            if (prov == "OpenRouter")
            {
                if (raw.Contains("openrouter/free") || _modelSelector.SelectedIndex <= 0) return "openrouter/free";
                return raw.Trim();
            }
            if (prov == "Gemini")
            {
                if (raw.StartsWith("Auto", StringComparison.OrdinalIgnoreCase)) return "gemini-flash-lite-latest";
                return string.IsNullOrWhiteSpace(raw) ? "gemini-flash-lite-latest" : raw.Trim();
            }
            return string.IsNullOrWhiteSpace(raw) ? "gpt-4o-mini" : raw.Trim();
        }

        private void UpdateGetKeyButtonText()
        {
            if (_getKeyBtn == null) return;
            bool isEn = IsEnglish;
            string prov = GetSelectedProvider();
            if (prov == "Gemini")
            {
                _getKeyBtn.Content = isEn
                    ? "🌐 Get Free Key (Google AI Studio)"
                    : "🌐 احصل على مفتاح مجاني (Google AI Studio)";
            }
            else if (prov == "OpenAI")
            {
                _getKeyBtn.Content = isEn
                    ? "🌐 Get API Key (OpenAI Platform)"
                    : "🌐 احصل على مفتاح API (OpenAI)";
            }
            else
            {
                _getKeyBtn.Content = isEn
                    ? "🌐 Get Free Key (OpenRouter.ai)"
                    : "🌐 احصل على مفتاح مجاني (OpenRouter.ai)";
            }
        }

        // ==========================================
        // 6. CHAT PANEL & COMPOSER
        // ==========================================
        private Grid CreateChatPanel()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Minimal Office Toolbar
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Collapsible Tools Drawer
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 2: Collapsible Macros Drawer
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 3: Chat Stream
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4: Composer

            _officeToolbar = CreateOfficeToolbar();
            Grid.SetRow(_officeToolbar, 0);
            grid.Children.Add(_officeToolbar);

            _toolsDrawer = CreateToolsDrawer();
            Grid.SetRow(_toolsDrawer, 1);
            grid.Children.Add(_toolsDrawer);

            _macrosDrawer = CreateMacrosDrawer();
            Grid.SetRow(_macrosDrawer, 2);
            grid.Children.Add(_macrosDrawer);

            _messagesStack = new StackPanel { Margin = new Thickness(10) };
            _heroWelcomeCard = CreateHeroWelcomeCard();
            _messagesStack.Children.Add(_heroWelcomeCard);

            _scrollViewer = new ScrollViewer
            {
                Content = _messagesStack,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Grid.SetRow(_scrollViewer, 3);
            grid.Children.Add(_scrollViewer);

            var bottomBar = CreateBottomBar();
            Grid.SetRow(bottomBar, 4);
            grid.Children.Add(bottomBar);

            return grid;
        }

        private Border CreateBottomBar()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(SurfaceHeader),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(10, 8, 10, 10)
            };

            var stack = new StackPanel();

            // Live Context Awareness Strip
            var ctxBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(20, 23, 30)),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 6)
            };
            var ctxDock = new DockPanel();
            var refreshCtxBtn = CreateIconButton("↻", "Refresh CAD Selection & Units / تحديث قراءة الرسمة", (s, e) => RefreshContextBar());
            refreshCtxBtn.FontSize = 11.5;
            refreshCtxBtn.Padding = new Thickness(4, 0, 4, 0);
            DockPanel.SetDock(refreshCtxBtn, Dock.Right);
            ctxDock.Children.Add(refreshCtxBtn);

            _codeBadgeBtn = CreateMiniPillButton("🌍 INTL ▾", Color.FromRgb(30, 41, 59), AccentCyan, (s, e) => ShowCodeQuickMenu());
            _codeBadgeBtn.BorderBrush = new SolidColorBrush(BorderSubtle);
            _codeBadgeBtn.BorderThickness = new Thickness(1);
            _codeBadgeBtn.Padding = new Thickness(6, 1, 6, 1);
            _codeBadgeBtn.Margin = new Thickness(4, 0, 4, 0);
            _codeBadgeBtn.FontSize = 10;
            _codeBadgeBtn.ToolTip = "Click to switch Building Code Profile / اضغط لتغيير كود البناء";
            DockPanel.SetDock(_codeBadgeBtn, Dock.Right);
            ctxDock.Children.Add(_codeBadgeBtn);

            _contextStripText = new TextBlock
            {
                Text = "📄 Active DWG  •  📐 Units  •  🎯 Sel: 0",
                Foreground = new SolidColorBrush(TextMuted),
                FontSize = 10.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            ctxDock.Children.Add(_contextStripText);
            ctxBorder.Child = ctxDock;
            stack.Children.Add(ctxBorder);

            // Image Attachment Preview Chip
            _attachmentChip = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, 56, 189, 248)),
                BorderBrush = new SolidColorBrush(AccentCyan),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4, 6, 4),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed
            };
            var chipDock = new DockPanel();
            var clearImgBtn = CreateMiniPillButton("✕", SurfaceCard, TextMuted, (s, e) => ClearAttachment());
            DockPanel.SetDock(clearImgBtn, Dock.Right);
            chipDock.Children.Add(clearImgBtn);

            _attachmentChipText = new TextBlock
            {
                Text = "",
                Foreground = new SolidColorBrush(AccentCyan),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            chipDock.Children.Add(_attachmentChipText);
            _attachmentChip.Child = chipDock;
            stack.Children.Add(_attachmentChip);

            // Input Box Card
            var inputCard = new Border
            {
                Background = new SolidColorBrush(SurfaceInput),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(2)
            };

            var inputGrid = new Grid();
            _inputPlaceholder = new TextBlock
            {
                Text = "Ask CAD AI or attach a hand sketch...",
                Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                FontSize = 11,
                FontStyle = FontStyles.Italic,
                Padding = new Thickness(10, 9, 10, 9),
                IsHitTestVisible = false,
                TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Visible
            };

            _inputBox = new TextBox
            {
                Background = Brushes.Transparent,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Height = 62,
                Padding = new Thickness(8),
                FontSize = 12
            };

            _inputBox.TextChanged += (s, e) =>
            {
                if (_inputPlaceholder != null)
                {
                    _inputPlaceholder.Visibility = string.IsNullOrEmpty(_inputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
                }
            };

            _inputBox.GotFocus += (s, e) =>
            {
                inputCard.BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246));
                inputCard.Background = new SolidColorBrush(Color.FromRgb(30, 34, 43));
                RefreshContextBar();
            };
            _inputBox.LostFocus += (s, e) =>
            {
                inputCard.BorderBrush = new SolidColorBrush(BorderSubtle);
                inputCard.Background = new SolidColorBrush(SurfaceInput);
            };

            _inputBox.KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter && (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) == 0)
                {
                    e.Handled = true;
                    SendMessage();
                }
            };

            inputGrid.Children.Add(_inputBox);
            inputGrid.Children.Add(_inputPlaceholder);
            inputCard.Child = inputGrid;
            stack.Children.Add(inputCard);

            // Bottom Action Row
            var optionsDock = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };

            _attachImgBtn = new Button
            {
                Content = "🖼️",
                ToolTip = "Attach Sketch or Plan Image / إرفاق صورة مخطط أو اسكتش",
                Background = new SolidColorBrush(SurfaceCard),
                Foreground = new SolidColorBrush(AccentCyan),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 8, 0),
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            _attachImgBtn.Click += AttachImage_Click;
            DockPanel.SetDock(_attachImgBtn, Dock.Left);
            optionsDock.Children.Add(_attachImgBtn);

            _autoExecuteChk = new CheckBox
            {
                Content = "Auto",
                ToolTip = "Auto-execute in CAD / تنفيذ تلقائي",
                IsChecked = ConfigManager.Current.AutoExecute,
                Foreground = new SolidColorBrush(TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 11,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _autoExecuteChk.Click += (s, e) => ConfigManager.SaveToggles(_autoExecuteChk.IsChecked ?? true, _smartZoomChk?.IsChecked ?? true);
            DockPanel.SetDock(_autoExecuteChk, Dock.Left);
            optionsDock.Children.Add(_autoExecuteChk);

            _smartZoomChk = new CheckBox
            {
                Content = "Zoom",
                ToolTip = "Zoom Extents after drawing / توسيط الرسمة بعد التنفيذ",
                IsChecked = ConfigManager.Current.SmartZoom,
                Foreground = new SolidColorBrush(TextMuted),
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 11,
                Margin = new Thickness(0, 0, 10, 0)
            };
            _smartZoomChk.Click += (s, e) => ConfigManager.SaveToggles(_autoExecuteChk?.IsChecked ?? true, _smartZoomChk.IsChecked ?? true);
            DockPanel.SetDock(_smartZoomChk, Dock.Left);
            optionsDock.Children.Add(_smartZoomChk);

            var sendGradient = new LinearGradientBrush(AccentBlue, AccentIndigo, new Point(0, 0), new Point(1, 1));
            var sendGlow = new DropShadowEffect
            {
                Color = AccentIndigo,
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.45
            };

            _sendBtn = new Button
            {
                Content = "Send 🚀",
                Background = sendGradient,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Padding = new Thickness(16, 6, 16, 6),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Effect = sendGlow,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(1.0, 1.0)
            };

            var scale = (ScaleTransform)_sendBtn.RenderTransform;
            _sendBtn.MouseEnter += (s, e) =>
            {
                if (_isDrafting) return;
                var anim = new System.Windows.Media.Animation.DoubleAnimation(1.04, TimeSpan.FromMilliseconds(140));
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
                sendGlow.BlurRadius = 16;
                sendGlow.Opacity = 0.75;
            };
            _sendBtn.MouseLeave += (s, e) =>
            {
                if (_isDrafting) return;
                var anim = new System.Windows.Media.Animation.DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140));
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
                sendGlow.BlurRadius = 12;
                sendGlow.Opacity = 0.45;
            };

            _sendBtn.Click += (s, e) => SendMessage();
            DockPanel.SetDock(_sendBtn, Dock.Right);
            optionsDock.Children.Add(_sendBtn);

            stack.Children.Add(optionsDock);
            border.Child = stack;
            return border;
        }

        private void AttachImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = IsEnglish ? "Select Architectural Sketch or Plan Image" : "اختر صورة اسكتش أو مخطط هندسي",
                Filter = "Images (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var info = new FileInfo(dlg.FileName);
                if (info.Length > 4 * 1024 * 1024)
                {
                    MessageBox.Show(
                        IsEnglish ? "Please choose an image smaller than 4 MB." : "يرجى اختيار صورة بحجم أقل من 4 ميجابايت.",
                        "CAD Studio Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                byte[] bytes = File.ReadAllBytes(dlg.FileName);
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                string mime = "image/png";
                if (ext == ".jpg" || ext == ".jpeg") mime = "image/jpeg";
                else if (ext == ".webp") mime = "image/webp";

                _pendingImageBase64 = Convert.ToBase64String(bytes);
                _pendingImageMime = mime;
                _pendingImageName = Path.GetFileName(dlg.FileName);

                _attachmentChipText.Text = string.Format("🖼️ {0} ({1} KB)", _pendingImageName, Math.Max(1, info.Length / 1024));
                _attachmentChip.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                AddSystemMessage("Image load error: " + ex.Message);
            }
        }

        private void ClearAttachment()
        {
            _pendingImageBase64 = string.Empty;
            _pendingImageMime = string.Empty;
            _pendingImageName = string.Empty;
            if (_attachmentChip != null) _attachmentChip.Visibility = Visibility.Collapsed;
        }

        private void PopulateCodeProfileSelector(string selectedCodeId)
        {
            if (_codeProfileSelector == null) return;
            bool prev = _suppressCodeSync;
            _suppressCodeSync = true;
            try
            {
                string targetId = CodeProfileCatalog.NormalizeId(selectedCodeId);
                _codeProfileSelector.Items.Clear();
                int matchIdx = 0;
                for (int i = 0; i < CodeProfileCatalog.AllProfiles.Count; i++)
                {
                    var p = CodeProfileCatalog.AllProfiles[i];
                    _codeProfileSelector.Items.Add(IsEnglish ? p.DisplayNameEn : p.DisplayNameAr);
                    if (string.Equals(p.Id, targetId, StringComparison.OrdinalIgnoreCase))
                    {
                        matchIdx = i;
                    }
                }
                if (_codeProfileSelector.Items.Count > 0)
                {
                    _codeProfileSelector.SelectedIndex = matchIdx;
                }
            }
            finally
            {
                _suppressCodeSync = prev;
            }
            UpdateCodeProfileSummary();
        }

        private string GetSelectedCodeProfileId()
        {
            int idx = _codeProfileSelector != null ? _codeProfileSelector.SelectedIndex : -1;
            if (idx >= 0 && idx < CodeProfileCatalog.AllProfiles.Count)
            {
                return CodeProfileCatalog.AllProfiles[idx].Id;
            }
            return CodeProfileCatalog.NormalizeId(ConfigManager.Current?.BuildingCodeProfile);
        }

        private void UpdateCodeProfileSummary()
        {
            if (_codeProfileSummary == null) return;
            var p = CodeProfileCatalog.GetProfile(GetSelectedCodeProfileId());
            _codeProfileSummary.Text = IsEnglish ? p.SummaryEn : p.SummaryAr;
        }

        private void ShowCodeQuickMenu()
        {
            if (_codeBadgeBtn == null) return;
            string currentId = CodeProfileCatalog.NormalizeId(ConfigManager.Current?.BuildingCodeProfile);
            var menu = new ContextMenu
            {
                Background = new SolidColorBrush(SurfaceCard),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1)
            };

            foreach (var profile in CodeProfileCatalog.AllProfiles)
            {
                var p = profile;
                var item = new MenuItem
                {
                    Header = IsEnglish ? p.DisplayNameEn : p.DisplayNameAr,
                    IsCheckable = true,
                    IsChecked = string.Equals(p.Id, currentId, StringComparison.OrdinalIgnoreCase),
                    Background = new SolidColorBrush(SurfaceCard),
                    Foreground = new SolidColorBrush(TextPrimary),
                    FontSize = 11.5
                };
                item.Click += (s, e) =>
                {
                    ConfigManager.SaveBuildingCodeProfile(p.Id);
                    PopulateCodeProfileSelector(p.Id);
                    RefreshContextBar();
                    AddSystemMessage(IsEnglish
                        ? string.Format("🏛️ Active Building Code Profile switched to: {0}\n{1}", p.DisplayNameEn, p.SummaryEn)
                        : string.Format("🏛️ تم تفعيل كود البناء: {0}\n{1}", p.DisplayNameAr, p.SummaryAr));
                };
                menu.Items.Add(item);
            }

            menu.PlacementTarget = _codeBadgeBtn;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
            menu.IsOpen = true;
        }

        public void RefreshContextBar()
        {
            var activeProfile = CodeProfileCatalog.GetProfile(ConfigManager.Current?.BuildingCodeProfile);
            if (_codeBadgeBtn != null)
            {
                _codeBadgeBtn.Content = activeProfile.ShortBadge + " ▾";
            }

            if (_contextStripText == null) return;
            try
            {
                var ctx = CadInspector.GetCurrentContext();
                string dwg = string.IsNullOrWhiteSpace(ctx.DrawingName) ? "Untitled" : Path.GetFileName(ctx.DrawingName);
                string roomPart = ctx.DetectedRooms.Count > 0
                    ? string.Format(IsEnglish ? "  •  🏠 {0} rooms" : "  •  🏠 {0} غرف", ctx.DetectedRooms.Count)
                    : string.Empty;
                string selLabel = IsEnglish
                    ? string.Format("🎯 Sel: {0}", ctx.SelectedCount)
                    : string.Format("🎯 محدد: {0}", ctx.SelectedCount);
                _contextStripText.Text = string.Format("📄 {0}  •  📐 {1}{2}  •  {3}", dwg, ctx.Units, roomPart, selLabel);
                _contextStripText.Foreground = (ctx.SelectedCount > 0 || ctx.DetectedRooms.Count > 0)
                    ? new SolidColorBrush(AccentCyan)
                    : new SolidColorBrush(TextMuted);
            }
            catch { }
        }

        // ==========================================
        // 7. LANGUAGE, STATE & MESSAGING
        // ==========================================
        private void ApplyLanguageUI()
        {
            bool isEn = IsEnglish;
            this.FlowDirection = isEn ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;

            _settingsBtn.ToolTip = isEn ? "Settings" : "الإعدادات";
            _newChatBtn.ToolTip = isEn ? "New Chat" : "محادثة جديدة";
            _welcomeTitle.Text = isEn ? "CAD AI STUDIO PRO Setup" : "إعدادات مساعد أوتوكاد الاحترافي";
            _welcomeDesc.Text = isEn
                ? "Get a free OpenRouter API key to use free AI models in AutoCAD, or connect Gemini / OpenAI."
                : "احصل على مفتاح OpenRouter مجاني لتشغيل موديلات الذكاء الاصطناعي ببلاش داخل أوتوكاد، أو استخدم Gemini / OpenAI.";
            _lblProvider.Text = isEn ? "AI Provider:" : "مزود الذكاء الاصطناعي:";
            UpdateGetKeyButtonText();
            _lblKey.Text = isEn ? "API Key:" : "مفتاح الـ API:";
            _lblModel.Text = isEn ? "AI Engine / Model:" : "محرك الذكاء الاصطناعي:";
            _lblOfficeHeading.Text = isEn ? "🏢 Design Office Standards (Optional)" : "🏢 معايير مكتب التصميم والبلوكات (اختياري)";
            if (_lblCodeProfile != null)
            {
                _lblCodeProfile.Text = isEn ? "🏛️ Building Code Profile (Country / Standard):" : "🏛️ كود البناء المعتمد (الدولة / الكود):";
            }
            PopulateCodeProfileSelector(ConfigManager.Current?.BuildingCodeProfile);
            _lblBlocksDir.Text = isEn ? "Office DWG Blocks Folder:" : "مجلد بلوكات المكتب (.dwg):";
            _lblStandardNote.Text = isEn ? "Office CAD Standard Rules:" : "ملاحظات وقواعد المكتب الهندسية:";
            _saveBtn.Content = isEn ? "💾 Save & Activate" : "💾 حفظ وتفعيل";
            _cancelSettingsBtn.Content = isEn ? "← Back" : "← رجوع";

            UpdateToolsToggleLabel();
            _boqToolBtn.Content = isEn ? "📊 BOQ" : "📊 حصر";
            _auditToolBtn.Content = isEn ? "🔍 Audit" : "🔍 فحص";
            _surveyToolBtn.Content = isEn ? "📍 Survey" : "📍 مساحة";
            _macrosToolBtn.Content = isEn ? "⚡ Macros" : "⚡ ماكرو";
            _undoToolBtn.Content = isEn ? "↩️ Undo" : "↩️ تراجع";

            _sendBtn.Content = isEn ? "Send 🚀" : "إرسال 🚀";
            _autoExecuteChk.Content = isEn ? "Auto" : "تنفيذ";
            _smartZoomChk.Content = isEn ? "Zoom" : "زووم";

            if (_inputPlaceholder != null)
            {
                _inputPlaceholder.Text = isEn
                    ? "Write in English or Arabic... (e.g. 'Draw villa', 'BOQ', 'Audit', 'Undo')"
                    : "اكتب طلبك بالعربي أو الإنجليزي... (مثال: ارسم شقة، حصر، فحص، مساحة، تراجع)";
            }

            if (_heroHintText != null)
            {
                _heroHintText.Text = isEn
                    ? "Type your engineering prompt below to start drafting in AutoCAD."
                    : "اكتب طلبك الهندسي في الصندوق بالأسفل للبدء مباشرة داخل أوتوكاد.";
            }

            if (_heroSubHintText != null)
            {
                _heroSubHintText.Text = isEn
                    ? "Architectural  •  Electrical MEP  •  Civil & Structural  •  Sketch Vision"
                    : "معماري  •  كهرباء وميكانيكا  •  مدني وإنشائي  •  تحليل الاسكتشات والصور";
            }

            RefreshContextBar();
        }

        private string GetActiveDrawingKey()
        {
            try
            {
                var doc = Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
                if (doc != null && !string.IsNullOrWhiteSpace(doc.Name))
                {
                    return doc.Name;
                }
            }
            catch { }
            return "Untitled";
        }

        public void OnActiveDrawingChanged()
        {
            RefreshContextBar();
            if (ConfigManager.HasValidKey() && !string.Equals(_loadedHistoryDrawingKey, GetActiveDrawingKey(), StringComparison.OrdinalIgnoreCase))
            {
                LoadHistoryForActiveDrawing();
            }
        }

        private void LoadHistoryForActiveDrawing()
        {
            if (_messagesStack == null) return;
            string dwgKey = GetActiveDrawingKey();
            _loadedHistoryDrawingKey = dwgKey;

            _conversationHistory.Clear();
            _messagesStack.Children.Clear();
            _heroWelcomeCard = CreateHeroWelcomeCard();
            _messagesStack.Children.Add(_heroWelcomeCard);

            var saved = ChatHistoryStore.Load(dwgKey);
            if (saved.Count > 0)
            {
                _heroTitleText.Text = "Welcome to Integrated CAD AI Chat Bot";
                _heroAuthorText.Text = "⚡ Developed by Eng. Michael Elmashat";

                AddSystemMessage(IsEnglish
                    ? string.Format("📂 Restored {0} saved chat messages for {1}.", saved.Count, Path.GetFileName(dwgKey))
                    : string.Format("📂 تم استرجاع {0} رسائل محفوظة لمشروع {1}.", saved.Count, Path.GetFileName(dwgKey)));

                string lastPrompt = string.Empty;
                foreach (var msg in saved)
                {
                    _conversationHistory.Add(msg);
                    if (string.Equals(msg.Role, "AI", StringComparison.OrdinalIgnoreCase))
                    {
                        AddAiBubble(msg, lastPrompt, isFromHistory: true);
                    }
                    else
                    {
                        lastPrompt = msg.Text;
                        AddUserBubble(msg);
                    }
                }
                _scrollViewer?.ScrollToEnd();
            }
            else
            {
                StartHeroWelcomeAnimation();
            }
        }

        private void RefreshViewState()
        {
            bool hasKey = ConfigManager.HasValidKey();
            bool isEn = IsEnglish;

            if (hasKey)
            {
                _setupPanel.Visibility = Visibility.Collapsed;
                _chatPanel.Visibility = Visibility.Visible;
                _statusText.Text = isEn ? "● Connected" : "● متصل";
                _statusText.Foreground = new SolidColorBrush(AccentEmerald);

                if (_loadedHistoryDrawingKey == null)
                {
                    LoadHistoryForActiveDrawing();
                }
                else if (string.IsNullOrEmpty(_heroTitleText?.Text))
                {
                    StartHeroWelcomeAnimation();
                }
            }
            else
            {
                _setupPanel.Visibility = Visibility.Visible;
                _chatPanel.Visibility = Visibility.Collapsed;
                _statusText.Text = isEn ? "○ Setup" : "○ إعدادات";
                _statusText.Foreground = new SolidColorBrush(AccentAmber);
            }

            if (_cancelSettingsBtn != null)
            {
                _cancelSettingsBtn.Visibility = hasKey ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ToggleSettings()
        {
            if (_setupPanel.Visibility == Visibility.Visible)
            {
                if (ConfigManager.HasValidKey())
                    RefreshViewState();
            }
            else
            {
                _suppressProviderSync = true;
                _suppressCodeSync = true;
                string prov = string.IsNullOrWhiteSpace(ConfigManager.Current.Provider)
                    ? ConfigManager.InferProviderFromKey(ConfigManager.Current.ApiKey)
                    : ConfigManager.Current.Provider;
                SetProviderSelector(prov);
                PopulateModelSelectorForProvider(prov, ConfigManager.Current.ModelName);
                PopulateCodeProfileSelector(ConfigManager.Current.BuildingCodeProfile);
                UpdateGetKeyButtonText();
                _apiKeyInput.Text = ConfigManager.Current.ApiKey;
                _blocksDirInput.Text = ConfigManager.Current.OfficeBlocksPath ?? string.Empty;
                _standardNoteInput.Text = ConfigManager.Current.OfficeStandardNote ?? string.Empty;
                _cancelSettingsBtn.Visibility = ConfigManager.HasValidKey() ? Visibility.Visible : Visibility.Collapsed;
                _suppressProviderSync = false;
                _suppressCodeSync = false;

                _setupPanel.Visibility = Visibility.Visible;
                _chatPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            string key = _apiKeyInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                string warn = IsEnglish ? "Please enter a valid API Key." : "يرجى إدخال مفتاح الـ API.";
                MessageBox.Show(warn, "CAD Studio Pro", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string provider = GetSelectedProvider();
            string model = GetSelectedModelId();
            string lang = _langSelector.SelectedIndex == 1 ? "en" : "ar";
            string blocksDir = _blocksDirInput?.Text?.Trim() ?? string.Empty;
            string stdNote = _standardNoteInput?.Text?.Trim() ?? string.Empty;
            string codeProfile = GetSelectedCodeProfileId();

            ConfigManager.Save(key, model, _autoExecuteChk?.IsChecked ?? true, lang, provider, _smartZoomChk?.IsChecked ?? true, blocksDir, stdNote, codeProfile);
            var activeProfile = CodeProfileCatalog.GetProfile(ConfigManager.Current.BuildingCodeProfile);
            RefreshViewState();
            RefreshContextBar();
            AddSystemMessage(IsEnglish
                ? string.Format("✅ Saved ({0} / {1} • {2}). Ready!", ConfigManager.Current.Provider, ConfigManager.Current.ModelName, activeProfile.ShortBadge)
                : string.Format("✅ تم الحفظ ({0} / {1} • {2}). جاهز للعمل!", ConfigManager.Current.Provider, ConfigManager.Current.ModelName, activeProfile.ShortBadge));
        }

        private void ResetChatSession()
        {
            _conversationHistory.Clear();
            string dwgKey = GetActiveDrawingKey();
            ChatHistoryStore.Clear(dwgKey);
            _loadedHistoryDrawingKey = dwgKey;
            ClearAttachment();
            _messagesStack.Children.Clear();
            _heroWelcomeCard = CreateHeroWelcomeCard();
            _messagesStack.Children.Add(_heroWelcomeCard);
            StartHeroWelcomeAnimation();
            RefreshContextBar();
        }

        public static string ClassifyLocalIntent(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt)) return "None";

            string p = prompt.Trim().ToLowerInvariant()
                .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا')
                .Replace('ة', 'ه').Replace('ى', 'ي');

            bool hasCreationVerb = Regex.IsMatch(p, @"\b(draw|create|generate|design|model|distribute|wire|build|extrude|stair|stairs|diffuser|sprinkler)\b");
            if (!hasCreationVerb)
            {
                string[] arabicCreationVerbs = new[]
                {
                    "ارسم", "صمم", "وزع", "انشئ", "اعمل مخطط", "اعمل لوحه", "اعمل رسمه", "اربط"
                };
                foreach (string v in arabicCreationVerbs)
                {
                    if (p.Contains(v)) { hasCreationVerb = true; break; }
                }
            }
            if (hasCreationVerb) return "None";

            if (p.Length <= 45 && (p.Contains("undo") || p.Contains("revert") || p.Contains("rollback") ||
                p.Contains("تراجع") || p.Contains("الغي اخر") || p.Contains("رجع اخر")))
            {
                return "Undo";
            }

            if (p.Length <= 40 && (p == "erase" || p == "clear" || p.Contains("erase all") || p.Contains("clear all") ||
                p.Contains("clear drawing") || p.Contains("clear screen") ||
                p.Contains("امسح كل") || p.Contains("امسح اللوحه") || p.Contains("امسح الشاشه") || p.Contains("نظف اللوحه") || p.Contains("نظف الشاشه")))
            {
                return "EraseAll";
            }

            if (p.Contains("audit") || p.Contains("qa/qc") || p.Contains("qaqc") || p.Contains("check drawing") ||
                p.Contains("clash") || p.Contains("health check") || p.Contains("فحص") || p.Contains("افحص") ||
                p.Contains("جوده اللوحه") || p.Contains("مراجعه اللوحه") || p.Contains("اخطاء الرسمه") || p.Contains("تعارض"))
            {
                return "Audit";
            }

            if (p.Contains("sheet a1") || p.Contains("layout a1") || p.Contains("طباعه a1") || p.Contains("لوحه طباعه a1"))
            {
                return "SheetA1";
            }

            if (p.Contains("print sheet") || p.Contains("print layout") || p.Contains("title block") || p.Contains("sheet a3") ||
                p.Contains("layout a3") || p.Contains("لوحه طباعه") || p.Contains("تجهيز لوحه الطباعه") || p.Contains("خرطوشه") || p.Contains("طباعه a3"))
            {
                return "SheetA3";
            }

            if (p.Contains("auto number") || p.Contains("autonumber") || p.Contains("door schedule") || p.Contains("column schedule") ||
                p.Contains("ترقيم الابواب") || p.Contains("ترقيم الاعمده") || p.Contains("جدول الابواب") || p.Contains("جدول الاعمده") || p.Contains("ترقيم تلقائي"))
            {
                return "Schedule";
            }

            if (p.Contains("finishes") || p.Contains("finish schedule") || p.Contains("room area") ||
                p.Contains("تشطيبات") || p.Contains("جدول التشطيبات") || p.Contains("حصر التشطيبات") || p.Contains("مساحات الغرف"))
            {
                return "Finishes";
            }

            if (p == "survey" || p == "مساحه" || p.Contains("import survey") || p.Contains("import csv") ||
                p.Contains("survey points") || p.Contains("total station") || p.Contains("gps points") ||
                p.Contains("نقاط مساحيه") || p.Contains("استيراد مساح") || p.Contains("استيراد نقاط") ||
                p.Contains("ملف المساحه") || p.Contains("توتال ستيشن"))
            {
                return "Survey";
            }

            if (p.Contains("boq") || p.Contains("bom") || p.Contains("bill of quantit") ||
                p.Contains("export excel") || p.Contains("export csv") || p.Contains("count blocks") ||
                p.Contains("حصر") || p.Contains("احصر") || p.Contains("جدول الكميات") ||
                p.Contains("تصدير اكسل") || p.Contains("عد البلوكات"))
            {
                return "Boq";
            }

            if (p.Contains("macro") || p.Contains("ماكرو") || p.Contains("الاوامر المحفوظه"))
            {
                return "Macros";
            }

            return "None";
        }

        private bool TryHandleLocalIntent(string prompt)
        {
            string intent = ClassifyLocalIntent(prompt);
            if (intent == "None") return false;

            var userMsg = new ChatMessage { Role = "User", Text = prompt };
            AddUserBubble(userMsg);

            switch (intent)
            {
                case "Undo":
                    RunOneClickUndo();
                    return true;
                case "Boq":
                    ShowBoqActionsCard();
                    return true;
                case "Finishes":
                    ShowFinishesActionsCard();
                    return true;
                case "Schedule":
                    RunAutoNumberSchedule(IsEnglish);
                    return true;
                case "SheetA3":
                    RunCreatePrintSheet("A3", IsEnglish);
                    return true;
                case "SheetA1":
                    RunCreatePrintSheet("A1", IsEnglish);
                    return true;
                case "Audit":
                    RunDrawingAudit();
                    return true;
                case "Survey":
                    ShowCivilSurveyCard();
                    return true;
                case "Macros":
                    if (_toolsDrawer != null) { _toolsDrawer.Visibility = Visibility.Collapsed; UpdateToolsToggleLabel(); }
                    RefreshMacrosDrawer();
                    if (_macrosDrawer != null) _macrosDrawer.Visibility = Visibility.Visible;
                    AddSystemMessage(IsEnglish ? "⚡ Opened Office Macros Library." : "⚡ تم فتح مكتبة الماكروز المحفوظة.");
                    return true;
                case "EraseAll":
                    ExecuteCodeInCad("(defun c:CAD_AI_CLEAR () (ai:erase-all) (princ))");
                    AddSystemMessage(IsEnglish ? "🧹 Cleared all drawing entities." : "🧹 تم مسح كافة العناصر من اللوحة.");
                    RefreshContextBar();
                    return true;
                default:
                    return false;
            }
        }

        private void ShowFinishesActionsCard()
        {
            bool isEn = IsEnglish;
            string dwg = Path.GetFileNameWithoutExtension(GetActiveDrawingKey());
            string msg = isEn
                ? "🏠 Room Area & Finishes Takeoff — Ready\n• Measures closed room polylines matched with labels (Floor m², Skirting m, Walls @ 2.8m, Ceiling m²)."
                : "🏠 حصر مساحات وتشطيبات الغرف جاهز\n• يحسب مساحات الغرف المغلقة والوزرات والدهانات (ارتفاع 2.8م) والأسقف.";

            var actions = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>(isEn ? "📥 Export Finishes CSV" : "📥 تصدير إكسل التشطيبات", () => RunFinishesExport(isEn, dwg)),
                new KeyValuePair<string, Action>(isEn ? "🧱 Insert Finishes Table" : "🧱 رسم جدول التشطيبات", () => RunFinishesCadTable(isEn))
            };
            AddOfficeActionCard(msg, AccentCyan, actions);
        }

        private async void SendMessage()
        {
            if (_isDrafting) return;
            string prompt = _inputBox.Text.Trim();
            bool hasImage = !string.IsNullOrWhiteSpace(_pendingImageBase64);
            if (string.IsNullOrWhiteSpace(prompt) && !hasImage) return;
            if (string.IsNullOrWhiteSpace(prompt) && hasImage)
            {
                prompt = IsEnglish
                    ? "Analyze this engineering sketch/image and generate accurate AutoCAD AutoLISP geometry with AIA layers and dimensions."
                    : "قم بتحليل هذا الاسكتش الهندسي وحوّله إلى رسمة أوتوكاد دقيقة بطبقات وأبعاد قياسية.";
            }

            // Local Bilingual Intent Pre-Router (matches Toolbar functions in Arabic & English with 0 API cost)
            if (!hasImage)
            {
                string quickIntent = ClassifyLocalIntent(prompt);
                if (quickIntent != "None")
                {
                    _inputBox.Text = string.Empty;
                    TryHandleLocalIntent(prompt);
                    _scrollViewer.ScrollToEnd();
                    return;
                }
            }

            _isDrafting = true;
            bool isEn = IsEnglish;
            string imgB64 = _pendingImageBase64;
            string imgMime = _pendingImageMime;
            string imgName = _pendingImageName;

            _inputBox.Text = string.Empty;
            ClearAttachment();
            _sendBtn.Opacity = 0.65;
            _sendBtn.Content = isEn ? "Drafting... ⏳" : "جاري الرسم... ⏳";
            _statusText.Text = isEn ? "⏳ Drafting..." : "⏳ جاري التوليد...";

            var userMsg = new ChatMessage { Role = "User", Text = prompt, ImageLabel = imgName };
            AddUserBubble(userMsg);

            var loadingIndicator = CreateLoadingIndicator(isEn);
            _messagesStack.Children.Add(loadingIndicator);
            _scrollViewer.ScrollToEnd();

            try
            {
                var context = CadInspector.GetCurrentContext();
                RefreshContextBar();

                string model = ConfigManager.Current.ModelName;
                string key = ConfigManager.Current.ApiKey;
                string lang = ConfigManager.Current.Language;
                string provider = ConfigManager.Current.Provider;

                var historySnapshot = new List<ChatMessage>(_conversationHistory);
                var aiMsg = await GeminiService.SendPromptAsync(
                    prompt, context, key, model, lang, "AUTO", provider, historySnapshot, imgB64, imgMime);

                _messagesStack.Children.Remove(loadingIndicator);
                AddAiBubble(aiMsg, prompt);

                if (aiMsg.HasCode && (_autoExecuteChk.IsChecked == true))
                {
                    aiMsg = await ExecuteWithSelfHealingAsync(aiMsg, prompt, context, key, model, lang, provider, isEn);
                }

                _conversationHistory.Add(userMsg);
                _conversationHistory.Add(aiMsg);
                while (_conversationHistory.Count > 30)
                {
                    _conversationHistory.RemoveAt(0);
                }
                ChatHistoryStore.Save(GetActiveDrawingKey(), _conversationHistory);
            }
            catch (Exception ex)
            {
                _messagesStack.Children.Remove(loadingIndicator);
                AddSystemMessage((isEn ? "Error: " : "خطأ: ") + ex.Message);
            }
            finally
            {
                _isDrafting = false;
                _sendBtn.Opacity = 1.0;
                _sendBtn.Content = isEn ? "Send 🚀" : "إرسال 🚀";
                _statusText.Text = isEn ? "● Connected" : "● متصل";
                _scrollViewer.ScrollToEnd();
            }
        }

        // ==========================================
        // 8. BUBBLE RENDERERS
        // ==========================================
        private Border CreateLoadingIndicator(bool isEn)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(SurfaceCard),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(4, 6, 36, 6),
                HorizontalAlignment = HorizontalAlignment.Left
            };

            var stack = new StackPanel();
            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            titleStack.Children.Add(new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(AccentCyan),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = isEn ? "Drafting CAD geometry..." : "جاري توليد المخطط الهندسي...",
                Foreground = new SolidColorBrush(TextPrimary),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(titleStack);

            stack.Children.Add(new ProgressBar
            {
                IsIndeterminate = true,
                Height = 3.5,
                BorderThickness = new Thickness(0),
                Background = new SolidColorBrush(SurfaceInput),
                Foreground = new SolidColorBrush(AccentBlue)
            });

            border.Child = stack;
            return border;
        }

        private void AddUserBubble(ChatMessage userMsg)
        {
            var border = new Border
            {
                Background = new LinearGradientBrush(AccentBlue, Color.FromRgb(29, 78, 216), new Point(0, 0), new Point(1, 1)),
                CornerRadius = new CornerRadius(12, 12, 2, 12),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(32, 6, 4, 6),
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var stack = new StackPanel();
            if (userMsg.HasImage)
            {
                stack.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(60, 0, 0, 0)),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 0, 5),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock
                    {
                        Text = "🖼️ " + userMsg.ImageLabel,
                        Foreground = new SolidColorBrush(AccentCyan),
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold
                    }
                });
            }

            stack.Children.Add(new TextBlock
            {
                Text = userMsg.Text,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                LineHeight = 18
            });

            border.Child = stack;
            _messagesStack.Children.Add(border);
        }

        private async Task<ChatMessage> ExecuteWithSelfHealingAsync(
            ChatMessage currentAiMsg,
            string originalPrompt,
            DrawingContext context,
            string key,
            string model,
            string lang,
            string provider,
            bool isEn)
        {
            ChatMessage activeMsg = currentAiMsg;
            bool zoom = _smartZoomChk?.IsChecked ?? true;

            for (int attempt = 0; attempt < 2; attempt++)
            {
                string execErr, statusFile;
                bool sent = CadExecutor.ExecuteLisp(activeMsg.CodeSnippet, out execErr, out statusFile, zoom);

                string failureReason = null;
                if (!sent)
                {
                    failureReason = execErr;
                }
                else if (!string.IsNullOrEmpty(statusFile))
                {
                    for (int poll = 0; poll < 20; poll++)
                    {
                        if (File.Exists(statusFile)) break;
                        await Task.Delay(120);
                    }

                    if (File.Exists(statusFile))
                    {
                        try
                        {
                            string statusLine = File.ReadAllText(statusFile).Trim();
                            File.Delete(statusFile);
                            if (statusLine.StartsWith("ERR|", StringComparison.OrdinalIgnoreCase))
                            {
                                failureReason = statusLine.Substring(4);
                            }
                            else if (statusLine.StartsWith("OK|", StringComparison.OrdinalIgnoreCase))
                            {
                                _statusText.Text = isEn ? "✓ Executed" : "✓ تم التنفيذ";
                                return activeMsg;
                            }
                        }
                        catch { }
                    }
                    else
                    {
                        _statusText.Text = isEn ? "✓ Executed" : "✓ تم التنفيذ";
                        return activeMsg;
                    }
                }

                if (string.IsNullOrEmpty(failureReason))
                {
                    return activeMsg;
                }

                // Attempt 1 self-healing repair via AI
                if (attempt == 0)
                {
                    _statusText.Text = isEn ? "🔧 Auto-fixing LISP..." : "🔧 تصحيح تلقائي...";
                    AddSystemMessage(isEn
                        ? "🔧 AutoLISP check caught an error — auto-repairing via AI:\n" + failureReason
                        : "🔧 تم اكتشاف خطأ في كود AutoLISP — جاري التصحيح التلقائي:\n" + failureReason);

                    string repairPrompt = string.Format(
                        "The previous AutoLISP script for request \"{0}\" failed with error: {1}\n" +
                        "Fix ALL syntax, parentheses, missing variables, or command issues. Return clean, complete executable ```lisp ... ``` with no `let` and no interactive commands.\n\nBroken code:\n```lisp\n{2}\n```",
                        originalPrompt, failureReason, activeMsg.CodeSnippet);

                    var healLoader = CreateLoadingIndicator(isEn);
                    _messagesStack.Children.Add(healLoader);
                    _scrollViewer.ScrollToEnd();

                    var repaired = await GeminiService.SendPromptAsync(repairPrompt, context, key, model, lang, "AUTO", provider, null);
                    _messagesStack.Children.Remove(healLoader);

                    if (repaired != null && repaired.HasCode)
                    {
                        AddAiBubble(repaired, originalPrompt + " [Auto-Fixed]");
                        activeMsg = repaired;
                        continue;
                    }
                }

                _statusText.Text = isEn ? "✗ Error" : "✗ خطأ";
                AddSystemMessage("⚠️ " + failureReason);
                break;
            }

            return activeMsg;
        }

        private void AddAiBubble(ChatMessage msg, string userPromptOrigin, bool isFromHistory = false)
        {
            var container = new StackPanel
            {
                Margin = new Thickness(4, 6, 20, 6),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            if (!string.IsNullOrWhiteSpace(msg.Text))
            {
                var textBorder = new Border
                {
                    Background = new SolidColorBrush(SurfaceCard),
                    CornerRadius = new CornerRadius(10, 10, 10, 2),
                    Padding = new Thickness(12, 10, 12, 10),
                    BorderBrush = new SolidColorBrush(BorderSubtle),
                    BorderThickness = new Thickness(1)
                };

                textBorder.Child = new TextBlock
                {
                    Text = msg.Text,
                    Foreground = new SolidColorBrush(TextPrimary),
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 11.8,
                    LineHeight = 18
                };
                container.Children.Add(textBorder);
            }

            if (msg.HasCode)
            {
                var codeCard = new Border
                {
                    Background = new SolidColorBrush(SurfaceCode),
                    CornerRadius = new CornerRadius(8),
                    BorderBrush = new SolidColorBrush(BorderSubtle),
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 6, 0, 0),
                    Padding = new Thickness(10)
                };

                var codeStack = new StackPanel();
                var headerDock = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };

                var dotsStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                dotsStack.Children.Add(CreateDot(AccentRed));
                dotsStack.Children.Add(CreateDot(AccentAmber));
                dotsStack.Children.Add(CreateDot(AccentEmerald));
                dotsStack.Children.Add(new TextBlock
                {
                    Text = "AutoLISP",
                    Foreground = new SolidColorBrush(AccentCyan),
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                DockPanel.SetDock(dotsStack, Dock.Left);
                headerDock.Children.Add(dotsStack);

                string snippet = msg.CodeSnippet;

                // Right-side action buttons: Copy, Save Macro, Run
                var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

                Button saveMacroBtn = null;
                saveMacroBtn = CreateMiniPillButton(IsEnglish ? "💾 Save" : "💾 حفظ", SurfaceCard, TextPrimary, (s, e) =>
                {
                    string macroName = DeriveMacroName(snippet, userPromptOrigin);
                    string savedPath, saveErr;
                    if (OfficeTools.SaveMacro(macroName, snippet, out savedPath, out saveErr))
                    {
                        saveMacroBtn.Content = IsEnglish ? "✓ Saved" : "✓ محفوظ";
                        saveMacroBtn.Foreground = new SolidColorBrush(AccentAmber);
                        RefreshMacrosDrawer();
                    }
                });
                btnRow.Children.Add(saveMacroBtn);

                Button copyBtn = null;
                copyBtn = CreateMiniPillButton("📋", SurfaceCard, TextMuted, (s, e) =>
                {
                    try
                    {
                        Clipboard.SetText(snippet);
                        copyBtn.Content = "✓";
                    }
                    catch { }
                });
                btnRow.Children.Add(copyBtn);

                bool isAuto = !isFromHistory && (_autoExecuteChk?.IsChecked == true);
                Button runBtn = null;
                runBtn = new Button
                {
                    Content = isAuto
                        ? (IsEnglish ? "⚡ Ran (↺)" : "⚡ نُفذ (↺)")
                        : (IsEnglish ? "▶ Run" : "▶ تنفيذ"),
                    Background = isAuto ? new SolidColorBrush(Color.FromRgb(25, 35, 48)) : new SolidColorBrush(AccentEmerald),
                    Foreground = isAuto ? new SolidColorBrush(Color.FromRgb(52, 211, 153)) : Brushes.White,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Padding = new Thickness(8, 3, 8, 3),
                    Margin = new Thickness(4, 0, 0, 0),
                    BorderThickness = new Thickness(isAuto ? 1 : 0),
                    BorderBrush = isAuto ? new SolidColorBrush(Color.FromRgb(52, 211, 153)) : null,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                runBtn.Click += (s, e) =>
                {
                    ExecuteCodeInCad(snippet);
                    runBtn.Content = IsEnglish ? "✓ Executed" : "✓ تم التنفيذ";
                };
                btnRow.Children.Add(runBtn);

                DockPanel.SetDock(btnRow, Dock.Right);
                headerDock.Children.Add(btnRow);
                codeStack.Children.Add(headerDock);

                codeStack.Children.Add(new TextBox
                {
                    Text = snippet,
                    Background = Brushes.Transparent,
                    Foreground = new SolidColorBrush(Color.FromRgb(253, 230, 138)),
                    FontFamily = new FontFamily("Consolas, Courier New"),
                    FontSize = 10.8,
                    IsReadOnly = true,
                    BorderThickness = new Thickness(0),
                    TextWrapping = TextWrapping.Wrap,
                    MaxHeight = 135,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                });

                codeCard.Child = codeStack;
                container.Children.Add(codeCard);
            }

            _messagesStack.Children.Add(container);
        }

        private static void OpenShellTarget(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return;
            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch { }
        }

        private string DeriveMacroName(string lispCode, string prompt)
        {
            var m = Regex.Match(lispCode ?? string.Empty, @"\(defun\s+c:([a-zA-Z0-9_\-]+)", RegexOptions.IgnoreCase);
            if (m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value))
            {
                return m.Groups[1].Value + "_" + DateTime.Now.ToString("HHmmss");
            }
            return "CAD_Macro_" + DateTime.Now.ToString("MMdd_HHmmss");
        }

        private Button CreateMiniPillButton(string label, Color bg, Color fg, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = label,
                Background = new SolidColorBrush(bg),
                Foreground = new SolidColorBrush(fg),
                BorderBrush = new SolidColorBrush(BorderSubtle),
                BorderThickness = new Thickness(1),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(6, 3, 6, 3),
                Margin = new Thickness(3, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private Border CreateDot(Color col)
        {
            return new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(col),
                Margin = new Thickness(0, 0, 4, 0)
            };
        }

        private void AddSystemMessage(string text)
        {
            var tb = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(TextMuted),
                FontSize = 11,
                FontStyle = FontStyles.Italic,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(6, 5, 6, 5)
            };
            _messagesStack.Children.Add(tb);
            _scrollViewer.ScrollToEnd();
        }

        private void ExecuteCodeInCad(string code)
        {
            bool zoom = _smartZoomChk?.IsChecked ?? true;
            string err;
            if (CadExecutor.ExecuteLisp(code, out err, zoom))
            {
                _statusText.Text = IsEnglish ? "✓ Executed" : "✓ تم التنفيذ";
            }
            else
            {
                _statusText.Text = IsEnglish ? "✗ Error" : "✗ خطأ";
                AddSystemMessage(err);
            }
        }
    }
}
