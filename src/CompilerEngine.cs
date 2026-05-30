using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.CSharp;

namespace GtaVModTools
{
    /// <summary>
    /// Compiles C# source code into .NET DLLs using the native Windows CSharpCodeProvider.
    /// Supports configurable references for GTA V modding frameworks.
    /// </summary>
    public class CompilerEngine
    {
        public class CompileResult
        {
            public bool Success;
            public string OutputPath;
            public List<string> Errors = new List<string>();
            public List<string> Warnings = new List<string>();
        }

        /// <summary>
        /// Compiles C# source files into a .NET DLL.
        /// </summary>
        /// <param name="sourceFiles">Paths to .cs source files</param>
        /// <param name="outputPath">Output DLL path</param>
        /// <param name="references">Additional assembly references</param>
        /// <param name="targetExe">If true, compile as .exe; otherwise .dll</param>
        /// <returns>Compilation result with errors/warnings</returns>
        public static CompileResult Compile(string[] sourceFiles, string outputPath,
            string[] references, bool targetExe)
        {
            CompileResult result = new CompileResult();

            using (CSharpCodeProvider provider = new CSharpCodeProvider(
                new Dictionary<string, string> { { "CompilerVersion", "v4.0" } }))
            {
                CompilerParameters parms = new CompilerParameters();
                parms.GenerateExecutable = targetExe;
                parms.OutputAssembly = outputPath;
                parms.GenerateInMemory = false;
                parms.TreatWarningsAsErrors = false;
                parms.IncludeDebugInformation = true;

                // Default references
                parms.ReferencedAssemblies.Add("System.dll");
                parms.ReferencedAssemblies.Add("System.Core.dll");
                parms.ReferencedAssemblies.Add("System.Drawing.dll");
                parms.ReferencedAssemblies.Add("System.Windows.Forms.dll");
                parms.ReferencedAssemblies.Add("Microsoft.CSharp.dll");
                parms.ReferencedAssemblies.Add("System.Xml.dll");
                parms.ReferencedAssemblies.Add("System.Xml.Linq.dll");

                // Additional references
                if (references != null)
                {
                    foreach (string r in references)
                    {
                        if (!string.IsNullOrEmpty(r))
                            parms.ReferencedAssemblies.Add(r);
                    }
                }

                // Read source files
                List<string> sources = new List<string>();
                foreach (string file in sourceFiles)
                {
                    try
                    {
                        sources.Add(File.ReadAllText(file));
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(string.Format("Error reading '{0}': {1}", file, ex.Message));
                    }
                }

                if (result.Errors.Count > 0)
                {
                    result.Success = false;
                    return result;
                }

                CompilerResults cr = provider.CompileAssemblyFromSource(parms, sources.ToArray());

                foreach (CompilerError error in cr.Errors)
                {
                    string msg = string.Format("{0}({1},{2}): {3} {4}: {5}",
                        error.FileName ?? "source",
                        error.Line, error.Column,
                        error.IsWarning ? "warning" : "error",
                        error.ErrorNumber, error.ErrorText);

                    if (error.IsWarning)
                        result.Warnings.Add(msg);
                    else
                        result.Errors.Add(msg);
                }

                result.Success = !cr.Errors.HasErrors;
                if (result.Success)
                    result.OutputPath = cr.PathToAssembly;
            }

            return result;
        }

        /// <summary>
        /// Compiles C# source code from a string into a DLL.
        /// </summary>
        public static CompileResult CompileFromSource(string source, string outputPath,
            string[] references, bool targetExe)
        {
            // Write to temp file and compile
            string tempFile = Path.GetTempFileName();
            try
            {
                File.WriteAllText(tempFile, source);
                return Compile(new string[] { tempFile }, outputPath, references, targetExe);
            }
            finally
            {
                try { File.Delete(tempFile); } catch { }
            }
        }

        /// <summary>
        /// Returns default reference paths for GTA V ScriptHookVDotNet mods.
        /// </summary>
        public static string[] GetGtaVDefaultReferences()
        {
            return new string[]
            {
                "System.dll",
                "System.Core.dll",
                "System.Drawing.dll",
                "System.Windows.Forms.dll"
            };
        }
    }
}
