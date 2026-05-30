using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace GtaVModTools
{
    public class MainForm : Form
    {
        // ── Top-level controls ─────────────────────────────────────────
        private TabControl tabControl;
        private StatusStrip statusBar;
        private ToolStripStatusLabel statusLabel;

        // ── Decompiler tab ─────────────────────────────────────────────
        private SplitContainer decompSplitter;
        private TreeView typeTree;
        private TabControl decompViewTabs;
        private RichTextBox csharpView;
        private RichTextBox ilView;
        private RichTextBox asmInfoView;
        private Button btnLoadDll;
        private Button btnSaveDecompiled;
        private Button btnSaveAllDecompiled;
        private Label lblLoadedDll;
        private Assembly loadedAssembly;

        // ── Compiler tab ───────────────────────────────────────────────
        private SplitContainer compSplitter;
        private RichTextBox codeEditor;
        private RichTextBox compileOutput;
        private Button btnCompile;
        private Button btnLoadScript;
        private Button btnSaveScript;
        private Button btnNewFromTemplate;
        private TextBox txtOutputPath;
        private TextBox txtReferences;
        private ComboBox cmbTemplate;
        private CheckBox chkCompileExe;
        private Label lblOutputPath;
        private Label lblReferences;

        // ── Reference tab ──────────────────────────────────────────────
        private RichTextBox guideView;

        // ── State ──────────────────────────────────────────────────────
        private Timer highlightTimer;
        private bool highlightPending;
        private bool initDone;

        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "GTA V Mod Tools — DLL Decompiler & Compiler";
            this.Size = new Size(1280, 820);
            this.MinimumSize = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.ForeColor = Color.FromArgb(220, 220, 220);
            this.Icon = SystemIcons.Application;
            this.Font = new Font("Segoe UI", 9f);

            // ── Status bar ─────────────────────────────────────────────
            statusBar = new StatusStrip();
            statusBar.BackColor = Color.FromArgb(0, 122, 204);
            statusLabel = new ToolStripStatusLabel("Ready");
            statusLabel.ForeColor = Color.White;
            statusBar.Items.Add(statusLabel);
            this.Controls.Add(statusBar);

            // ── Highlight timer ────────────────────────────────────────
            highlightTimer = new Timer();
            highlightTimer.Interval = 600;
            highlightTimer.Tick += delegate
            {
                highlightTimer.Stop();
                if (highlightPending)
                {
                    highlightPending = false;
                    SyntaxHighlighter.Highlight(codeEditor);
                }
            };

            // ── Tab control ────────────────────────────────────────────
            tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.Font = new Font("Segoe UI", 10f);

            TabPage decompTab = new TabPage("  Decompiler  ");
            TabPage compTab = new TabPage("  Compiler  ");
            TabPage refTab = new TabPage("  Modding Guide  ");

            BuildDecompilerTab(decompTab);
            BuildCompilerTab(compTab);
            BuildReferenceTab(refTab);

            tabControl.TabPages.Add(decompTab);
            tabControl.TabPages.Add(compTab);
            tabControl.TabPages.Add(refTab);

            this.Controls.Add(tabControl);
        }

        // ════════════════════════════════════════════════════════════════
        //  DECOMPILER TAB
        // ════════════════════════════════════════════════════════════════
        private void BuildDecompilerTab(TabPage page)
        {
            page.BackColor = Color.FromArgb(30, 30, 30);

            // Toolbar panel
            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 44;
            toolbar.BackColor = Color.FromArgb(37, 37, 38);
            toolbar.Padding = new Padding(6, 6, 6, 6);

            btnLoadDll = MakeButton("Load DLL...", 110);
            btnLoadDll.Click += BtnLoadDll_Click;
            btnLoadDll.Location = new Point(6, 7);

            btnSaveDecompiled = MakeButton("Save Selected", 120);
            btnSaveDecompiled.Click += BtnSaveDecompiled_Click;
            btnSaveDecompiled.Location = new Point(124, 7);
            btnSaveDecompiled.Enabled = false;

            btnSaveAllDecompiled = MakeButton("Save All", 90);
            btnSaveAllDecompiled.Click += BtnSaveAllDecompiled_Click;
            btnSaveAllDecompiled.Location = new Point(252, 7);
            btnSaveAllDecompiled.Enabled = false;

            lblLoadedDll = new Label();
            lblLoadedDll.Text = "No DLL loaded";
            lblLoadedDll.ForeColor = Color.Gray;
            lblLoadedDll.Location = new Point(352, 12);
            lblLoadedDll.AutoSize = true;

            toolbar.Controls.Add(btnLoadDll);
            toolbar.Controls.Add(btnSaveDecompiled);
            toolbar.Controls.Add(btnSaveAllDecompiled);
            toolbar.Controls.Add(lblLoadedDll);

            // Splitter: tree | code views
            decompSplitter = new SplitContainer();
            decompSplitter.Dock = DockStyle.Fill;
            decompSplitter.SplitterDistance = 300;
            decompSplitter.BackColor = Color.FromArgb(30, 30, 30);
            decompSplitter.Panel1.BackColor = Color.FromArgb(30, 30, 30);
            decompSplitter.Panel2.BackColor = Color.FromArgb(30, 30, 30);

            // Tree view
            typeTree = new TreeView();
            typeTree.Dock = DockStyle.Fill;
            typeTree.BackColor = Color.FromArgb(30, 30, 30);
            typeTree.ForeColor = Color.FromArgb(220, 220, 220);
            typeTree.Font = new Font("Consolas", 9.5f);
            typeTree.BorderStyle = BorderStyle.None;
            typeTree.ShowNodeToolTips = true;
            typeTree.AfterSelect += TypeTree_AfterSelect;
            decompSplitter.Panel1.Controls.Add(typeTree);

            // Code view tabs (C# | IL | Assembly Info)
            decompViewTabs = new TabControl();
            decompViewTabs.Dock = DockStyle.Fill;

            TabPage csharpPage = new TabPage("C# Source");
            csharpView = MakeCodeBox();
            csharpPage.Controls.Add(csharpView);

            TabPage ilPage = new TabPage("IL Disassembly");
            ilView = MakeCodeBox();
            ilPage.Controls.Add(ilView);

            TabPage infoPage = new TabPage("Assembly Info");
            asmInfoView = MakeCodeBox();
            infoPage.Controls.Add(asmInfoView);

            decompViewTabs.TabPages.Add(csharpPage);
            decompViewTabs.TabPages.Add(ilPage);
            decompViewTabs.TabPages.Add(infoPage);
            decompSplitter.Panel2.Controls.Add(decompViewTabs);

            page.Controls.Add(decompSplitter);
            page.Controls.Add(toolbar);
        }

        private void BtnLoadDll_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Select .NET DLL to decompile";
                dlg.Filter = "DLL files (*.dll)|*.dll|EXE files (*.exe)|*.exe|All files (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                    LoadAssembly(dlg.FileName);
            }
        }

        private void LoadAssembly(string path)
        {
            try
            {
                Status("Loading assembly...");
                loadedAssembly = Assembly.LoadFile(path);
                lblLoadedDll.Text = Path.GetFileName(path);
                lblLoadedDll.ForeColor = Color.FromArgb(78, 201, 176);
                PopulateTypeTree();
                ShowAssemblyInfo();
                btnSaveDecompiled.Enabled = true;
                btnSaveAllDecompiled.Enabled = true;
                Status(string.Format("Loaded: {0}", Path.GetFileName(path)));
            }
            catch (BadImageFormatException)
            {
                MessageBox.Show(
                    "This DLL is not a .NET assembly (it may be a native C++ DLL).\n\n" +
                    "This decompiler works with .NET (managed) DLLs such as those\n" +
                    "created with ScriptHookVDotNet (C# mods).\n\n" +
                    "Native ASI/C++ mod DLLs require a native disassembler.",
                    "Not a .NET Assembly", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Status("Error: Not a .NET assembly");
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format("Failed to load assembly:\n{0}", ex.Message),
                    "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Status("Load failed");
            }
        }

        private void PopulateTypeTree()
        {
            typeTree.Nodes.Clear();
            if (loadedAssembly == null) return;

            Type[] types;
            try { types = loadedAssembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex)
            {
                types = Array.FindAll(ex.Types, t => t != null);
            }

            // Group by namespace
            Dictionary<string, TreeNode> nsNodes = new Dictionary<string, TreeNode>();
            TreeNode root = new TreeNode(loadedAssembly.GetName().Name);
            root.Tag = "assembly";

            foreach (Type t in types)
            {
                if (t.IsNested) continue;
                string ns = t.Namespace ?? "(global)";
                TreeNode nsNode;
                if (!nsNodes.TryGetValue(ns, out nsNode))
                {
                    nsNode = new TreeNode(ns);
                    nsNode.Tag = "namespace";
                    nsNode.ForeColor = Color.FromArgb(220, 220, 170);
                    nsNodes[ns] = nsNode;
                    root.Nodes.Add(nsNode);
                }
                AddTypeNode(nsNode, t);
            }

            typeTree.Nodes.Add(root);
            root.Expand();
            foreach (TreeNode ns in root.Nodes) ns.Expand();
        }

        private void AddTypeNode(TreeNode parent, Type type)
        {
            string icon = type.IsInterface ? "I " :
                           type.IsEnum ? "E " :
                           type.IsValueType ? "S " :
                           type.IsAbstract && type.IsSealed ? "SC " : "C ";
            TreeNode node = new TreeNode(icon + CSharpReconstructor.FormatCSharpType(type));
            node.Tag = type;
            node.ForeColor = Color.FromArgb(78, 201, 176);
            node.ToolTipText = type.FullName;

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            // Constructors
            foreach (ConstructorInfo ctor in type.GetConstructors(flags))
            {
                TreeNode cn = new TreeNode("ctor " + FormatParams(ctor.GetParameters()));
                cn.Tag = ctor;
                cn.ForeColor = Color.FromArgb(220, 220, 170);
                node.Nodes.Add(cn);
            }

            // Methods
            foreach (MethodInfo method in type.GetMethods(flags))
            {
                if (method.IsSpecialName) continue;
                string ret = CSharpReconstructor.FormatCSharpType(method.ReturnType);
                TreeNode mn = new TreeNode(string.Format("M {0}({1}) : {2}",
                    method.Name, FormatParams(method.GetParameters()), ret));
                mn.Tag = method;
                mn.ForeColor = Color.FromArgb(220, 220, 170);
                node.Nodes.Add(mn);
            }

            // Properties
            foreach (PropertyInfo prop in type.GetProperties(flags))
            {
                TreeNode pn = new TreeNode(string.Format("P {0} : {1}",
                    prop.Name, CSharpReconstructor.FormatCSharpType(prop.PropertyType)));
                pn.Tag = prop;
                pn.ForeColor = Color.FromArgb(156, 220, 254);
                node.Nodes.Add(pn);
            }

            // Fields
            foreach (FieldInfo field in type.GetFields(flags))
            {
                if (field.IsSpecialName) continue;
                TreeNode fn = new TreeNode(string.Format("F {0} : {1}",
                    field.Name, CSharpReconstructor.FormatCSharpType(field.FieldType)));
                fn.Tag = field;
                fn.ForeColor = Color.FromArgb(156, 220, 254);
                node.Nodes.Add(fn);
            }

            // Events
            foreach (EventInfo ev in type.GetEvents(flags))
            {
                TreeNode en = new TreeNode(string.Format("E {0}", ev.Name));
                en.Tag = ev;
                en.ForeColor = Color.FromArgb(220, 220, 170);
                node.Nodes.Add(en);
            }

            // Nested types
            foreach (Type nested in type.GetNestedTypes(flags))
            {
                AddTypeNode(node, nested);
            }

            parent.Nodes.Add(node);
        }

        private string FormatParams(ParameterInfo[] parms)
        {
            if (parms.Length == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < parms.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(CSharpReconstructor.FormatCSharpType(parms[i].ParameterType));
            }
            return sb.ToString();
        }

        private void TypeTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            object tag = e.Node.Tag;
            if (tag == null) return;

            if (tag is Type)
            {
                Type t = (Type)tag;
                csharpView.Text = CSharpReconstructor.ReconstructType(t);
                SyntaxHighlighter.Highlight(csharpView);
                ilView.Text = "// Select a method to view IL disassembly";
            }
            else if (tag is MethodBase)
            {
                MethodBase mb = (MethodBase)tag;
                csharpView.Text = CSharpReconstructor.ReconstructMethod(mb);
                SyntaxHighlighter.Highlight(csharpView);
                ilView.Text = ILDisassembler.Disassemble(mb);
            }
            else if (tag is PropertyInfo)
            {
                PropertyInfo pi = (PropertyInfo)tag;
                StringBuilder sb = new StringBuilder();
                sb.AppendFormat("// Property: {0}.{1}", pi.DeclaringType.Name, pi.Name);
                sb.AppendLine();
                sb.AppendFormat("{0} {1} {{ ",
                    CSharpReconstructor.FormatCSharpType(pi.PropertyType), pi.Name);
                if (pi.CanRead) sb.Append("get; ");
                if (pi.CanWrite) sb.Append("set; ");
                sb.AppendLine("}");

                csharpView.Text = sb.ToString();
                SyntaxHighlighter.Highlight(csharpView);

                // Show getter/setter IL
                sb.Clear();
                MethodInfo getter = pi.GetGetMethod(true);
                MethodInfo setter = pi.GetSetMethod(true);
                if (getter != null)
                {
                    sb.AppendLine("// --- getter ---");
                    sb.AppendLine(ILDisassembler.Disassemble(getter));
                }
                if (setter != null)
                {
                    sb.AppendLine("// --- setter ---");
                    sb.AppendLine(ILDisassembler.Disassemble(setter));
                }
                ilView.Text = sb.ToString();
            }
            else if (tag is FieldInfo)
            {
                FieldInfo fi = (FieldInfo)tag;
                csharpView.Text = string.Format("// Field: {0}.{1}\n{2}{3} {4};",
                    fi.DeclaringType.Name, fi.Name,
                    fi.IsStatic ? "static " : "",
                    CSharpReconstructor.FormatCSharpType(fi.FieldType), fi.Name);
                SyntaxHighlighter.Highlight(csharpView);
                ilView.Text = "// Fields have no IL body";
            }
            else if (tag is string && (string)tag == "assembly")
            {
                ShowAssemblyInfo();
            }
        }

        private void ShowAssemblyInfo()
        {
            if (loadedAssembly == null) return;
            StringBuilder sb = new StringBuilder();
            AssemblyName name = loadedAssembly.GetName();
            sb.AppendFormat("Assembly:   {0}", name.FullName);
            sb.AppendLine();
            sb.AppendFormat("Version:    {0}", name.Version);
            sb.AppendLine();
            sb.AppendFormat("Runtime:    {0}", loadedAssembly.ImageRuntimeVersion);
            sb.AppendLine();
            sb.AppendFormat("Location:   {0}", loadedAssembly.Location);
            sb.AppendLine();
            sb.AppendLine();

            sb.AppendLine("Referenced Assemblies:");
            foreach (AssemblyName refAsm in loadedAssembly.GetReferencedAssemblies())
            {
                sb.AppendFormat("  {0} v{1}", refAsm.Name, refAsm.Version);
                sb.AppendLine();
            }
            sb.AppendLine();

            sb.AppendLine("Custom Attributes:");
            try
            {
                foreach (object attr in loadedAssembly.GetCustomAttributes(false))
                {
                    sb.AppendFormat("  [{0}]", attr.GetType().Name);
                    sb.AppendLine();
                }
            }
            catch { }

            sb.AppendLine();
            sb.AppendLine("Types:");
            Type[] types;
            try { types = loadedAssembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = Array.FindAll(ex.Types, t => t != null); }

            foreach (Type t in types)
            {
                sb.AppendFormat("  {0}", t.FullName);
                sb.AppendLine();
            }

            asmInfoView.Text = sb.ToString();
            csharpView.Text = CSharpReconstructor.ReconstructAssembly(loadedAssembly);
            SyntaxHighlighter.Highlight(csharpView);
        }

        private void BtnSaveDecompiled_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(csharpView.Text)) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save decompiled source";
                dlg.Filter = "C# files (*.cs)|*.cs|Text files (*.txt)|*.txt";
                dlg.FileName = "decompiled.cs";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(dlg.FileName, csharpView.Text);
                    Status(string.Format("Saved to {0}", dlg.FileName));
                }
            }
        }

        private void BtnSaveAllDecompiled_Click(object sender, EventArgs e)
        {
            if (loadedAssembly == null) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save full decompiled assembly";
                dlg.Filter = "C# files (*.cs)|*.cs";
                dlg.FileName = loadedAssembly.GetName().Name + "_decompiled.cs";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string source = CSharpReconstructor.ReconstructAssembly(loadedAssembly);
                    File.WriteAllText(dlg.FileName, source);
                    Status(string.Format("Full decompilation saved to {0}", dlg.FileName));
                }
            }
        }

        // ════════════════════════════════════════════════════════════════
        //  COMPILER TAB
        // ════════════════════════════════════════════════════════════════
        private void BuildCompilerTab(TabPage page)
        {
            page.BackColor = Color.FromArgb(30, 30, 30);

            // Toolbar panel
            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = 80;
            toolbar.BackColor = Color.FromArgb(37, 37, 38);
            toolbar.Padding = new Padding(6, 6, 6, 6);

            // Row 1: buttons
            btnNewFromTemplate = MakeButton("New from Template:", 140);
            btnNewFromTemplate.Location = new Point(6, 7);
            btnNewFromTemplate.Click += BtnNewFromTemplate_Click;

            cmbTemplate = new ComboBox();
            cmbTemplate.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTemplate.Location = new Point(152, 8);
            cmbTemplate.Width = 180;
            cmbTemplate.BackColor = Color.FromArgb(51, 51, 55);
            cmbTemplate.ForeColor = Color.White;
            cmbTemplate.FlatStyle = FlatStyle.Flat;
            cmbTemplate.Items.AddRange(GtaVTemplates.GetTemplateNames());
            cmbTemplate.SelectedIndex = 0;

            btnLoadScript = MakeButton("Load .cs", 90);
            btnLoadScript.Location = new Point(345, 7);
            btnLoadScript.Click += BtnLoadScript_Click;

            btnSaveScript = MakeButton("Save .cs", 90);
            btnSaveScript.Location = new Point(442, 7);
            btnSaveScript.Click += BtnSaveScript_Click;

            btnCompile = MakeButton("  COMPILE  ", 120);
            btnCompile.Location = new Point(545, 7);
            btnCompile.BackColor = Color.FromArgb(0, 122, 204);
            btnCompile.FlatAppearance.BorderColor = Color.FromArgb(0, 100, 180);
            btnCompile.Click += BtnCompile_Click;

            chkCompileExe = new CheckBox();
            chkCompileExe.Text = ".exe";
            chkCompileExe.ForeColor = Color.White;
            chkCompileExe.Location = new Point(675, 10);
            chkCompileExe.AutoSize = true;

            // Row 2: output path and references
            lblOutputPath = new Label();
            lblOutputPath.Text = "Output:";
            lblOutputPath.ForeColor = Color.LightGray;
            lblOutputPath.Location = new Point(6, 45);
            lblOutputPath.AutoSize = true;

            txtOutputPath = new TextBox();
            txtOutputPath.Location = new Point(60, 43);
            txtOutputPath.Width = 340;
            txtOutputPath.BackColor = Color.FromArgb(51, 51, 55);
            txtOutputPath.ForeColor = Color.White;
            txtOutputPath.BorderStyle = BorderStyle.FixedSingle;
            txtOutputPath.Text = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.Desktop), "MyGtaMod.dll");

            lblReferences = new Label();
            lblReferences.Text = "Refs:";
            lblReferences.ForeColor = Color.LightGray;
            lblReferences.Location = new Point(410, 45);
            lblReferences.AutoSize = true;

            txtReferences = new TextBox();
            txtReferences.Location = new Point(450, 43);
            txtReferences.Width = 400;
            txtReferences.BackColor = Color.FromArgb(51, 51, 55);
            txtReferences.ForeColor = Color.White;
            txtReferences.BorderStyle = BorderStyle.FixedSingle;
            txtReferences.Text = ""; // extra refs separated by ;

            toolbar.Controls.Add(btnNewFromTemplate);
            toolbar.Controls.Add(cmbTemplate);
            toolbar.Controls.Add(btnLoadScript);
            toolbar.Controls.Add(btnSaveScript);
            toolbar.Controls.Add(btnCompile);
            toolbar.Controls.Add(chkCompileExe);
            toolbar.Controls.Add(lblOutputPath);
            toolbar.Controls.Add(txtOutputPath);
            toolbar.Controls.Add(lblReferences);
            toolbar.Controls.Add(txtReferences);

            // Splitter: code editor | output
            compSplitter = new SplitContainer();
            compSplitter.Dock = DockStyle.Fill;
            compSplitter.Orientation = Orientation.Horizontal;
            compSplitter.SplitterDistance = 450;
            compSplitter.BackColor = Color.FromArgb(30, 30, 30);

            codeEditor = MakeCodeBox();
            codeEditor.ReadOnly = false;
            codeEditor.Text = GtaVTemplates.BasicScript;
            SyntaxHighlighter.Highlight(codeEditor);
            codeEditor.TextChanged += CodeEditor_TextChanged;
            initDone = true;
            compSplitter.Panel1.Controls.Add(codeEditor);

            compileOutput = MakeCodeBox();
            compileOutput.Font = new Font("Consolas", 9.5f);
            compileOutput.ForeColor = Color.FromArgb(200, 200, 200);
            compSplitter.Panel2.Controls.Add(compileOutput);

            page.Controls.Add(compSplitter);
            page.Controls.Add(toolbar);
        }

        private void CodeEditor_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (!initDone || highlightTimer == null) return;
                highlightPending = true;
                highlightTimer.Stop();
                highlightTimer.Start();
            }
            catch (Exception) { }
        }

        private void BtnNewFromTemplate_Click(object sender, EventArgs e)
        {
            int idx = cmbTemplate.SelectedIndex;
            if (idx < 0) idx = 0;
            codeEditor.Text = GtaVTemplates.GetTemplate(idx);
            SyntaxHighlighter.Highlight(codeEditor);
            Status("Template loaded: " + cmbTemplate.SelectedItem);
        }

        private void BtnLoadScript_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Load C# script";
                dlg.Filter = "C# files (*.cs)|*.cs|All files (*.*)|*.*";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    codeEditor.Text = File.ReadAllText(dlg.FileName);
                    SyntaxHighlighter.Highlight(codeEditor);
                    Status("Loaded: " + dlg.FileName);
                }
            }
        }

        private void BtnSaveScript_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save C# script";
                dlg.Filter = "C# files (*.cs)|*.cs";
                dlg.FileName = "MyMod.cs";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(dlg.FileName, codeEditor.Text);
                    Status("Saved: " + dlg.FileName);
                }
            }
        }

        private void BtnCompile_Click(object sender, EventArgs e)
        {
            compileOutput.Clear();
            string output = txtOutputPath.Text.Trim();
            if (string.IsNullOrEmpty(output))
            {
                compileOutput.AppendText("Error: Please specify an output path.\n");
                return;
            }

            // Ensure output directory exists
            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                try { Directory.CreateDirectory(dir); }
                catch (Exception ex)
                {
                    compileOutput.AppendText("Error creating output directory: " + ex.Message + "\n");
                    return;
                }
            }

            Status("Compiling...");
            compileOutput.AppendText("Compiling using native Windows CSharpCodeProvider...\n");
            compileOutput.AppendText(string.Format("Output: {0}\n", output));
            compileOutput.AppendText(string.Format("Target: {0}\n\n",
                chkCompileExe.Checked ? "Executable (.exe)" : "Library (.dll)"));

            // Parse extra references
            List<string> refs = new List<string>();
            string refText = txtReferences.Text.Trim();
            if (!string.IsNullOrEmpty(refText))
            {
                foreach (string r in refText.Split(';'))
                {
                    string trimmed = r.Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                        refs.Add(trimmed);
                }
            }

            CompilerEngine.CompileResult result = CompilerEngine.CompileFromSource(
                codeEditor.Text, output, refs.ToArray(), chkCompileExe.Checked);

            if (result.Success)
            {
                compileOutput.SelectionColor = Color.FromArgb(78, 201, 176);
                compileOutput.AppendText("BUILD SUCCEEDED\n");
                compileOutput.SelectionColor = Color.FromArgb(200, 200, 200);
                compileOutput.AppendText(string.Format("\nOutput: {0}\n", result.OutputPath));
                compileOutput.AppendText(string.Format("File size: {0:N0} bytes\n",
                    new FileInfo(result.OutputPath).Length));

                if (result.Warnings.Count > 0)
                {
                    compileOutput.AppendText(string.Format("\n{0} warning(s):\n", result.Warnings.Count));
                    foreach (string w in result.Warnings)
                    {
                        compileOutput.SelectionColor = Color.Yellow;
                        compileOutput.AppendText("  " + w + "\n");
                    }
                }

                compileOutput.AppendText("\nTo use this mod:\n");
                compileOutput.AppendText("  1. Install ScriptHookV + ScriptHookVDotNet in GTA V folder\n");
                compileOutput.AppendText("  2. Copy the .dll to GTA V\\scripts\\ folder\n");
                compileOutput.AppendText("  3. Launch GTA V\n");

                Status("Build succeeded!");
            }
            else
            {
                compileOutput.SelectionColor = Color.FromArgb(255, 100, 100);
                compileOutput.AppendText("BUILD FAILED\n\n");
                compileOutput.SelectionColor = Color.FromArgb(200, 200, 200);
                compileOutput.AppendText(string.Format("{0} error(s):\n", result.Errors.Count));
                foreach (string err in result.Errors)
                {
                    compileOutput.SelectionColor = Color.FromArgb(255, 100, 100);
                    compileOutput.AppendText("  " + err + "\n");
                }

                if (result.Warnings.Count > 0)
                {
                    compileOutput.AppendText(string.Format("\n{0} warning(s):\n", result.Warnings.Count));
                    foreach (string w in result.Warnings)
                    {
                        compileOutput.SelectionColor = Color.Yellow;
                        compileOutput.AppendText("  " + w + "\n");
                    }
                }

                Status("Build failed");
            }
        }

        // ════════════════════════════════════════════════════════════════
        //  REFERENCE / GUIDE TAB
        // ════════════════════════════════════════════════════════════════
        private void BuildReferenceTab(TabPage page)
        {
            page.BackColor = Color.FromArgb(30, 30, 30);
            guideView = MakeCodeBox();
            guideView.Text = GtaVTemplates.GetModdingGuide();
            page.Controls.Add(guideView);
        }

        // ════════════════════════════════════════════════════════════════
        //  HELPERS
        // ════════════════════════════════════════════════════════════════
        private Button MakeButton(string text, int width)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Width = width;
            btn.Height = 28;
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = Color.FromArgb(62, 62, 66);
            btn.ForeColor = Color.White;
            btn.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 84);
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private RichTextBox MakeCodeBox()
        {
            RichTextBox rtb = new RichTextBox();
            rtb.Dock = DockStyle.Fill;
            rtb.BorderStyle = BorderStyle.None;
            rtb.ReadOnly = true;
            rtb.WordWrap = false;
            rtb.DetectUrls = false;
            SyntaxHighlighter.ApplyDarkTheme(rtb);
            return rtb;
        }

        private void Status(string msg)
        {
            statusLabel.Text = msg;
        }
    }
}
