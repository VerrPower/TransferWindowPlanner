using System;
using System.ComponentModel;
using System.Globalization;

using KSP;
using UnityEngine;
using KSPPluginFramework;

using TWP_KACWrapper;

namespace TransferWindowPlanner
{
    [WindowInitials(TooltipsEnabled = true, Visible = false, DragEnabled = true, Caption = "TWP Settings")]
    class TWPWindowSettings : MonoBehaviourWindowPlus
    {
        internal TransferWindowPlanner mbTWP;
        internal Settings settings;

        internal DropDownList ddlSettingsTab;
        private DropDownList ddlSettingsSkin;
        private DropDownList ddlSettingsButtonStyle;
        internal DropDownList ddlSettingsCalendar;

        private String strGuiScale;
        private String strAlarmMargin;
        private String strEarthYear;
        private String strEarthMonth;
        private String strEarthDay;

        internal Int32 WindowWidth = 380;
        internal Int32 WindowHeight = 280;

        internal enum SettingsTabs
        {
            [Description("General Properties")] General,
            [Description("Alarm Clock Integration")] AlarmIntegration,
            [Description("Calendar Control")] Calendar,
            [Description("About...")] About,
        }

        internal override void OnAwake()
        {
            base.OnAwake();

            settings = TransferWindowPlanner.settings;
            WindowRect = new Rect(0, 0, WindowWidth, WindowHeight);
            TooltipMouseOffset = new Vector2d(-10, 10);

            ddlSettingsTab = new DropDownList(KSPPluginFramework.EnumExtensions.ToEnumDescriptions<SettingsTabs>(), this);

            ddlSettingsSkin = new DropDownList(KSPPluginFramework.EnumExtensions.ToEnumDescriptions<Settings.DisplaySkin>(), (Int32)settings.SelectedSkin, this);
            ddlSettingsSkin.OnSelectionChanged += ddlSettingsSkin_SelectionChanged;

            ddlSettingsButtonStyle = new DropDownList(KSPPluginFramework.EnumExtensions.ToEnumDescriptions<Settings.ButtonStyleEnum>(), (Int32)settings.ButtonStyleChosen, this);
            ddlSettingsButtonStyle.OnSelectionChanged += ddlSettingsButtonStyle_OnSelectionChanged;

            ddlSettingsCalendar = new DropDownList(KSPPluginFramework.EnumExtensions.ToEnumDescriptions<CalendarTypeEnum>(), this);
            ddlSettingsCalendar.Items.Remove(CalendarTypeEnum.Custom.Description());
            ddlSettingsCalendar.OnSelectionChanged += ddlSettingsCalendar_OnSelectionChanged;

            ddlManager.AddDDL(ddlSettingsCalendar);
            ddlManager.AddDDL(ddlSettingsButtonStyle);
            ddlManager.AddDDL(ddlSettingsSkin);
            ddlManager.AddDDL(ddlSettingsTab);

            onWindowVisibleChanged += TWPWindowSettings_onWindowVisibleChanged;
            SyncInputFields();
            UpdateWindowSize();
        }

        void TWPWindowSettings_onWindowVisibleChanged(MonoBehaviourWindow sender, bool NewVisibleState)
        {
            if (!NewVisibleState)
                return;

            ddlSettingsTab.SelectedIndex = settings.VersionAttentionFlag ? (Int32)SettingsTabs.About : (Int32)SettingsTabs.General;
            settings.VersionAttentionFlag = false;

            SyncInputFields();
            UpdateWindowSize();
            PositionAtRootDefault();
        }

        internal override void OnGUIOnceOnly()
        {
            ddlManager.DropDownGlyphs = new GUIContentWithStyle(Resources.btnDropDown, Styles.styleDropDownGlyph);
            ddlManager.DropDownSeparators = new GUIContentWithStyle("", Styles.styleSeparatorV);
        }

        internal override void OnGUIEvery()
        {
            UpdateWindowSize();
            DragRect = new Rect(0, 0, WindowWidth - 34, 24);

            if (Visible && blnFlightUIVisible && !(HighLogic.LoadedScene == GameScenes.FLIGHT && PauseMenu.isOpen))
                DrawFixedSettingsGUI();

            ddlManager.CloseOnOutsideClicks();
        }

        private void DrawFixedSettingsGUI()
        {
            Matrix4x4 matrixDefault = GUI.matrix;
            Int32 depthDefault = GUI.depth;
            Single guiScale = Mathf.Clamp(GuiScale, 1.0f, 3.0f);

            try
            {
                GUI.skin = SkinsLibrary.CurrentSkin;

                if (ClampToScreen)
                    WindowRect = WindowRect.ClampToScreen(ClampToScreenOffset, guiScale);

                GUI.matrix = Matrix4x4.Scale(new Vector3(guiScale, guiScale, 1.0f)) * matrixDefault;
                GUI.depth = -100;

                if (WindowStyle == null)
                    WindowRect = GUI.Window(WindowID, WindowRect, DrawFixedSettingsWindowInternal, WindowCaption);
                else
                    WindowRect = GUI.Window(WindowID, WindowRect, DrawFixedSettingsWindowInternal, WindowCaption, WindowStyle);
            }
            finally
            {
                GUI.depth = depthDefault;
                GUI.matrix = matrixDefault;
            }
        }

        private void DrawFixedSettingsWindowInternal(Int32 id)
        {
            DrawWindowPre(id);
            DrawWindow(id);
            DrawWindowPost(id);

            if (DragEnabled)
            {
                if (DragRect.height == 0 && DragRect.width == 0)
                    GUI.DragWindow();
                else
                    GUI.DragWindow(DragRect);
            }
        }

        internal void PositionAtRootDefault()
        {
            if (mbTWP == null || mbTWP.windowMain == null)
                return;

            WindowRect = new Rect(
                mbTWP.windowMain.WindowRect.x + mbTWP.windowMain.WindowRect.width - WindowWidth,
                mbTWP.windowMain.WindowRect.y,
                WindowWidth,
                WindowHeight);
        }

        void ddlSettingsSkin_SelectionChanged(DropDownList sender, int OldIndex, int NewIndex)
        {
            settings.SelectedSkin = (Settings.DisplaySkin)NewIndex;
            SkinsLibrary.SetCurrent(settings.SelectedSkin.ToString());
            settings.Save();
        }

        void ddlSettingsCalendar_OnSelectionChanged(DropDownList sender, int OldIndex, int NewIndex)
        {
            settings.SelectedCalendar = (CalendarTypeEnum)NewIndex;
            settings.Save();

            switch (settings.SelectedCalendar)
            {
                case CalendarTypeEnum.KSPStock:
                    KSPDateStructure.SetKSPStockCalendar();
                    break;
                case CalendarTypeEnum.Earth:
                    KSPDateStructure.SetEarthCalendar(settings.EarthEpoch);
                    SyncEarthEpochInputs();
                    break;
                case CalendarTypeEnum.Custom:
                    KSPDateStructure.SetCustomCalendar();
                    break;
                default:
                    KSPDateStructure.SetKSPStockCalendar();
                    break;
            }

            UpdateWindowSize();
            mbTWP.windowMain.ResetWindow();
        }

        void ddlSettingsButtonStyle_OnSelectionChanged(MonoBehaviourWindowPlus.DropDownList sender, int OldIndex, int NewIndex)
        {
            settings.ButtonStyleChosen = (Settings.ButtonStyleEnum)NewIndex;
            settings.Save();

            switch ((Settings.ButtonStyleEnum)OldIndex)
            {
                case Settings.ButtonStyleEnum.Toolbar:
                    mbTWP.DestroyToolbarButton(mbTWP.btnToolbar);
                    break;
                case Settings.ButtonStyleEnum.Launcher:
                    mbTWP.DestroyAppLauncherButton();
                    break;
            }

            switch ((Settings.ButtonStyleEnum)NewIndex)
            {
                case Settings.ButtonStyleEnum.Toolbar:
                    mbTWP.btnToolbar = mbTWP.InitToolbarButton();
                    break;
                case Settings.ButtonStyleEnum.Launcher:
                    mbTWP.btnAppLauncher = mbTWP.InitAppLauncherButton();
                    break;
            }
        }

        internal override void DrawWindow(int id)
        {
            UpdateWindowSize();

            if (GUI.Button(new Rect(WindowWidth - 32, 2, 30, 20), "X", "ButtonSettings"))
            {
                Visible = false;
                return;
            }

            GUI.Label(new Rect(10, 30, 118, 20), "Settings Section", Styles.styleTextHeading);
            DrawDropDown(new Rect(132, 28, WindowWidth - 150, 24), ddlSettingsTab);

            switch ((SettingsTabs)ddlSettingsTab.SelectedIndex)
            {
                case SettingsTabs.General:
                    DrawGeneral();
                    break;
                case SettingsTabs.AlarmIntegration:
                    DrawAlarm();
                    break;
                case SettingsTabs.Calendar:
                    DrawCalendar();
                    break;
                case SettingsTabs.About:
                    DrawAbout();
                    break;
            }
        }

        private void DrawGeneral()
        {
            Rect styleBox = new Rect(10, 62, WindowWidth - 20, 68);
            GUI.Box(styleBox, "", Styles.styleSettingsArea);
            GUI.Label(new Rect(20, 72, 70, 20), "Styling:", Styles.styleTextHeading);
            GUI.Label(new Rect(20, 98, 70, 20), "Button:", Styles.styleTextHeading);
            DrawDropDown(new Rect(92, 70, WindowWidth - 112, 22), ddlSettingsSkin);
            DrawDropDown(new Rect(92, 96, WindowWidth - 112, 22), ddlSettingsButtonStyle);

            if (!settings.BlizzyToolbarIsAvailable && settings.ButtonStyleChosen == Settings.ButtonStyleEnum.Toolbar)
            {
                if (GUI.Button(new Rect(92, 122, WindowWidth - 112, 22), new GUIContent("Not Installed. Click for Toolbar Info", "Click to open your browser and find out more about the Common Toolbar"), Styles.styleTextCenterGreen))
                    Application.OpenURL("https://forum.kerbalspaceprogram.com/index.php?/topic/161857--");
            }

            GUI.Label(new Rect(10, 140, 90, 20), "GUI Scale:", Styles.styleTextHeading);
            strGuiScale = GUI.TextField(new Rect(100, 138, 58, 22), strGuiScale ?? "", Styles.styleTextField);
            GUI.Label(new Rect(164, 140, 16, 20), "x", Styles.styleTextHeading);
            if (GUI.Button(new Rect(184, 138, 50, 22), "Set"))
                ApplyGuiScaleInput();

            GUI.Label(new Rect(10, 170, 220, 20), "Click Through Protection", Styles.styleTextHeading);
            GUI.Box(new Rect(10, 192, WindowWidth - 20, 82), "", Styles.styleSettingsArea);
            if (DrawToggleRect(new Rect(20, 198, 260, 18), ref settings.ClickThroughProtect_KSC, "Prevent in Space Center", Styles.styleToggle))
            {
                if (!settings.ClickThroughProtect_KSC && HighLogic.LoadedScene == GameScenes.SPACECENTER)
                    mbTWP.RemoveInputLock();
                settings.Save();
            }
            if (DrawToggleRect(new Rect(20, 218, 260, 18), ref settings.ClickThroughProtect_Editor, "Prevent in Editors", Styles.styleToggle))
            {
                if (!settings.ClickThroughProtect_Editor && HighLogic.LoadedScene == GameScenes.EDITOR)
                    mbTWP.RemoveInputLock();
                settings.Save();
            }
            if (DrawToggleRect(new Rect(20, 238, 260, 18), ref settings.ClickThroughProtect_Flight, "Prevent in Flight", Styles.styleToggle))
            {
                if (!settings.ClickThroughProtect_Flight && HighLogic.LoadedScene == GameScenes.FLIGHT)
                    mbTWP.RemoveInputLock();
                settings.Save();
            }
            if (DrawToggleRect(new Rect(20, 258, 280, 18), ref settings.ClickThroughProtect_Tracking, "Prevent in Tracking Station", Styles.styleToggle))
            {
                if (!settings.ClickThroughProtect_Tracking && HighLogic.LoadedScene == GameScenes.TRACKSTATION)
                    mbTWP.RemoveInputLock();
                settings.Save();
            }
        }

        private void DrawAlarm()
        {
            GUI.Box(new Rect(10, 62, WindowWidth - 20, WindowHeight - 72), "", Styles.styleSettingsArea);
            GUI.Label(new Rect(20, 72, 180, 20), "Alarm Clock Options", Styles.styleTextHeading);

            GUI.Label(new Rect(20, 100, 75, 20), "Margin", Styles.styleText);
            strAlarmMargin = GUI.TextField(new Rect(96, 98, 78, 22), strAlarmMargin ?? "", Styles.styleTextField);
            GUI.Label(new Rect(182, 100, 50, 20), "(hours)", Styles.styleTextYellow);
            if (GUI.Button(new Rect(238, 98, 42, 22), "Set"))
                ApplyAlarmMarginInput();

            if (!TWP_KACWrapper.KACWrapper.AssemblyExists)
            {
                GUI.Label(new Rect(20, 132, WindowWidth - 40, 20), "KAC is not installed, using the stock alarm clock app");
                return;
            }

            if (DrawToggleRect(new Rect(20, 132, 220, 20), ref settings.ForceUseStockAlarmClock, "Use stock alarm clock", Styles.styleToggle))
                settings.Save();

            if (settings.ForceUseStockAlarmClock)
                return;

            if (TWP_KACWrapper.KACWrapper.NeedUpgrade)
            {
                if (GUI.Button(new Rect(20, 160, WindowWidth - 40, 24), new GUIContent("You need a newer version of KAC", "Click to open your browser and download a newer Kerbal Alarm Clock"), Styles.styleTextCenterGreen))
                    Application.OpenURL("https://forum.kerbalspaceprogram.com/index.php?/topic/22809--");
            }
            else if (!TWP_KACWrapper.KACWrapper.InstanceExists)
            {
                GUI.Label(new Rect(20, 160, WindowWidth - 40, 20), "KAC is not loaded in this scene, so we can't configure", Styles.styleTextGreen);
                GUI.Label(new Rect(20, 180, WindowWidth - 40, 20), "the integration options", Styles.styleTextGreen);
            }
            else
            {
                DrawLayoutArea(new Rect(20, 158, WindowWidth - 40, 44), () =>
                {
                    if (KACWrapper.KAC.DrawAlarmActionChoice(ref settings.KACAlarmAction, "Action:", 90, 38))
                        settings.Save();
                });
            }
        }

        private void DrawCalendar()
        {
            GUI.Label(new Rect(10, 62, 160, 20), "General Settings", Styles.styleTextHeading);
            GUI.Box(new Rect(10, 84, WindowWidth - 20, 58), "", Styles.styleSettingsArea);
            GUI.Label(new Rect(20, 94, 70, 20), "Calendar:", Styles.styleTextHeading);
            DrawDropDown(new Rect(94, 92, WindowWidth - 112, 22), ddlSettingsCalendar);

            if (DrawToggleRect(new Rect(20, 118, 280, 20), ref settings.ShowCalendarToggle, "Show Calendar Toggle in Main Window", Styles.styleToggle))
                settings.Save();

            if (settings.SelectedCalendar != CalendarTypeEnum.Earth)
                return;

            GUI.Label(new Rect(10, 152, 160, 20), "Earth Settings", Styles.styleTextHeading);
            GUI.Box(new Rect(10, 174, WindowWidth - 20, 72), "", Styles.styleSettingsArea);
            GUI.Label(new Rect(20, 184, 82, 20), "Earth Epoch:");
            strEarthYear = GUI.TextField(new Rect(104, 182, 54, 22), strEarthYear ?? "", Styles.styleTextField);
            strEarthMonth = GUI.TextField(new Rect(164, 182, 38, 22), strEarthMonth ?? "", Styles.styleTextField);
            strEarthDay = GUI.TextField(new Rect(208, 182, 38, 22), strEarthDay ?? "", Styles.styleTextField);

            if (GUI.Button(new Rect(254, 182, 42, 22), "Set"))
                ApplyEarthEpochInput();

            if (GUI.Button(new Rect(WindowWidth - 154, 214, 136, 22), "Reset Earth Epoch"))
            {
                KSPDateStructure.SetEarthCalendar();
                settings.EarthEpoch = KSPDateStructure.CustomEpochEarth.ToString("yyyy-MM-dd");
                SyncEarthEpochInputs();
                settings.Save();
                mbTWP.windowMain.ResetWindow();
            }
        }

        private void DrawAbout()
        {
            GUI.Label(new Rect(10, 62, 160, 20), "Version Check", Styles.styleTextHeading);
            GUI.Box(new Rect(10, 84, WindowWidth - 20, 116), "", Styles.styleSettingsArea);

            if (DrawToggleRect(new Rect(20, 92, 170, 20), ref settings.DailyVersionCheck, "Check Version Daily", Styles.styleToggle))
                settings.Save();

            if (GUI.Button(new Rect(WindowWidth - 154, 92, 136, 22), "Check Version Now"))
            {
                settings.VersionCheck(mbTWP, true);
                settings.VersionAttentionFlag = false;
            }

            GUI.Label(new Rect(20, 124, 150, 20), "Last Check Attempt:");
            GUI.Label(new Rect(20, 144, 150, 20), "Current Version:");
            GUI.Label(new Rect(20, 164, 150, 20), "Last Version from Web:");
            GUI.Label(new Rect(176, 124, WindowWidth - 196, 20), settings.VersionCheckDate_AttemptString, Styles.styleTextGreen);
            GUI.Label(new Rect(176, 144, WindowWidth - 196, 20), settings.Version, Styles.styleTextGreen);

            if (settings.VersionCheckRunning)
            {
                Int32 intDots = Convert.ToInt32(Math.Truncate(DateTime.Now.Millisecond / 250d)) + 1;
                GUI.Label(new Rect(176, 164, WindowWidth - 196, 20), String.Format("{0} Checking", new String('.', intDots)), Styles.styleTextYellowBold);
            }
            else
            {
                GUIStyle style = settings.VersionAvailable ? Styles.styleTextYellowBold : Styles.styleTextGreen;
                GUI.Label(new Rect(176, 164, WindowWidth - 196, 20), String.Format("{0} @ {1}", settings.VersionWeb, settings.VersionCheckDate_SuccessString), style);
            }

            if (settings.VersionAvailable)
            {
                if (GUI.Button(new Rect(70, 176, WindowWidth - 140, 22), "Updated Version Available - Click Here", Styles.styleTextYellowBold))
                    Application.OpenURL("https://github.com/Nazfib/TransferWindowPlanner/releases");
            }

            GUI.Box(new Rect(10, 214, WindowWidth - 20, 48), "", Styles.styleSettingsArea);
            GUI.Label(new Rect(20, 228, 100, 20), "GitHub Page:", Styles.styleTextHeading);
            if (GUI.Button(new Rect(128, 226, 120, 22), "Click Here", Styles.styleTextCenterGreen))
                Application.OpenURL("http://github.com/Nazfib/TransferWindowPlanner/");
        }

        private void DrawDropDown(Rect rect, DropDownList ddl)
        {
            ddl.SetListBoxOffset(new Vector2(rect.x, rect.y));
            GUILayout.BeginArea(rect);
            ddl.DrawButton();
            GUILayout.EndArea();
        }

        private void DrawLayoutArea(Rect rect, Action draw)
        {
            GUILayout.BeginArea(rect);
            draw();
            GUILayout.EndArea();
        }

        private Boolean DrawToggleRect(Rect rect, ref Boolean value, String text, GUIStyle style)
        {
            Boolean oldValue = value;
            value = GUI.Toggle(rect, value, text, style);
            return oldValue != value;
        }

        private void UpdateWindowSize()
        {
            WindowHeight = GetWindowHeightForSelectedTab();
            WindowRect.width = WindowWidth;
            WindowRect.height = WindowHeight;
            WindowOptions = new GUILayoutOption[] {
                GUILayout.Width(WindowWidth),
                GUILayout.Height(WindowHeight)
            };
        }

        private Int32 GetWindowHeightForSelectedTab()
        {
            switch ((SettingsTabs)ddlSettingsTab.SelectedIndex)
            {
                case SettingsTabs.General:
                    return 280;
                case SettingsTabs.AlarmIntegration:
                    return 220;
                case SettingsTabs.Calendar:
                    return settings.SelectedCalendar == CalendarTypeEnum.Earth ? 255 : 150;
                case SettingsTabs.About:
                    return 285;
                default:
                    return 280;
            }
        }

        private void SyncInputFields()
        {
            strGuiScale = Settings.NormalizeGuiScale(settings.GuiScale).ToString("0.0", CultureInfo.InvariantCulture);
            strAlarmMargin = settings.AlarmMargin.ToString(CultureInfo.InvariantCulture);
            SyncEarthEpochInputs();
        }

        private void SyncEarthEpochInputs()
        {
            strEarthYear = KSPDateStructure.CustomEpochEarth.Year.ToString();
            strEarthMonth = KSPDateStructure.CustomEpochEarth.Month.ToString();
            strEarthDay = KSPDateStructure.CustomEpochEarth.Day.ToString();
        }

        private void ApplyGuiScaleInput()
        {
            Single parsed;
            if (!Single.TryParse(strGuiScale, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                !Single.TryParse(strGuiScale, out parsed))
            {
                parsed = settings.GuiScale;
            }

            settings.GuiScale = Settings.NormalizeGuiScale(parsed);
            strGuiScale = settings.GuiScale.ToString("0.0", CultureInfo.InvariantCulture);
            settings.Save();
            mbTWP.ApplyWindowGuiScale();
        }

        private void ApplyAlarmMarginInput()
        {
            Double parsed;
            if (!Double.TryParse(strAlarmMargin, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                !Double.TryParse(strAlarmMargin, out parsed))
            {
                strAlarmMargin = settings.AlarmMargin.ToString(CultureInfo.InvariantCulture);
                return;
            }

            settings.AlarmMargin = parsed;
            strAlarmMargin = settings.AlarmMargin.ToString(CultureInfo.InvariantCulture);
            settings.Save();
        }

        private void ApplyEarthEpochInput()
        {
            try
            {
                KSPDateStructure.SetEarthCalendar(strEarthYear.ToInt32(), strEarthMonth.ToInt32(), strEarthDay.ToInt32());
                settings.EarthEpoch = KSPDateStructure.CustomEpochEarth.ToString("yyyy-MM-dd");
                SyncEarthEpochInputs();
                settings.Save();
                mbTWP.windowMain.ResetWindow();
            }
            catch (Exception)
            {
                LogFormatted("Unable to set the Epoch date using the values provided-{0}-{1}-{2}", strEarthYear, strEarthMonth, strEarthDay);
            }
        }
    }
}
