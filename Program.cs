using System;
using System.IO;
using System.Collections.Generic;
using System.Xml;


namespace netcorever
{
    public class Program
    {
        private static readonly string[] DefaultProjectTypes = { "csproj", "fsproj", "vbproj" };

        private static int _projectCount = 0;
        private static int _coreCount = 0;
        private static int _frameworkCount = 0;
        private static int _multipleCount = 0;
        private static int _noFrameworkFoundCount = 0;

        public static int Main(string[] args)
        {
            return Run(args, Console.Out);
        }

        public static int Run(string[] args, TextWriter output)
        {
            ResetCounts();
            bool shouldPrintSummary = true;

            try
            {
                if (!TryResolveStartingPath(args, Directory.GetCurrentDirectory(), out string path, out bool showHelp, out string errorMessage))
                {
                    shouldPrintSummary = false;
                    output.WriteLine(errorMessage);
                    return 1;
                }

                if (showHelp)
                {
                    shouldPrintSummary = false;
                    output.WriteLine("Usage: netcorever [path] | [-p|--path <path>]");
                    return 0;
                }

                if (!Directory.Exists(path))
                {
                    output.WriteLine($"Could not find a part of the path '{path}'.");
                    return 1;
                }

                // Here's the algorithm:
                //  1. Find the project files (*.csproj, *.fsproj, *.vbproj) files in the target directory.
                //  2. Report on said files
                //  3. Get list of directories in target directory.
                //  4. For each directory, return to step 1. Recursively.
                ReportOnCurrentDirectory(path, DefaultProjectTypes, output);
                return 0;
            }
            catch (Exception e)
            {
                output.WriteLine(e.Message);
                return 1;
            }
            finally
            {
                if (shouldPrintSummary)
                {
                    output.WriteLine("{0} project(s) found.", _projectCount);
                    output.WriteLine("{0} .NET Core project(s) found", _coreCount);
                    output.WriteLine("{0} .NET Framework project(s) found", _frameworkCount);
                    output.WriteLine("{0} .NET Multi-framework project(s) found", _multipleCount);
                    if (_noFrameworkFoundCount > 0) output.WriteLine("{0} project(s) had No Framework found", _noFrameworkFoundCount);
                }
            }
        }

        public static bool TryResolveStartingPath(
            string[] args,
            string defaultDirectory,
            out string resolvedPath,
            out bool showHelp,
            out string errorMessage)
        {
            resolvedPath = defaultDirectory;
            showHelp = false;
            errorMessage = string.Empty;

            if (args == null || args.Length == 0)
            {
                return true;
            }

            string specifiedPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase))
                {
                    showHelp = true;
                    return true;
                }

                if (string.Equals(arg, "-p", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--path", StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]))
                    {
                        errorMessage = $"Missing value for '{arg}'.";
                        return false;
                    }

                    if (specifiedPath != null)
                    {
                        errorMessage = "Only one starting path may be specified.";
                        return false;
                    }

                    specifiedPath = args[++i];
                    continue;
                }

                const string pathPrefix = "--path=";
                if (arg.StartsWith(pathPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string value = arg.Substring(pathPrefix.Length);
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        errorMessage = "Missing value for '--path'.";
                        return false;
                    }

                    if (specifiedPath != null)
                    {
                        errorMessage = "Only one starting path may be specified.";
                        return false;
                    }

                    specifiedPath = value;
                    continue;
                }

                if (arg.StartsWith("-", StringComparison.Ordinal))
                {
                    errorMessage = $"Unknown option '{arg}'.";
                    return false;
                }

                if (specifiedPath != null)
                {
                    errorMessage = "Only one starting path may be specified.";
                    return false;
                }

                specifiedPath = arg;
            }

            if (!string.IsNullOrWhiteSpace(specifiedPath))
            {
                resolvedPath = Path.GetFullPath(specifiedPath);
            }

            return true;
        }

        private static void ResetCounts()
        {
            _projectCount = 0;
            _coreCount = 0;
            _frameworkCount = 0;
            _multipleCount = 0;
            _noFrameworkFoundCount = 0;
        }

        private static void ReportOnCurrentDirectory(string path, IEnumerable<string> projectTypes, TextWriter output)
        {
            // Search and report on project file(s) in the chosen path
            // TODO: Project type should be optional command-line switch
            foreach (string projectType in projectTypes)
            {
                foreach (string pf in ReportResults(path, projectType))
                {
                    output.WriteLine(pf);
                }
            }
            DirectoryInfo d = new DirectoryInfo(path);

            foreach (DirectoryInfo di in d.GetDirectories())
                ReportOnCurrentDirectory(di.FullName, projectTypes, output);
        }

        private static string GetVersionFromProjectFile(string projectFileName)
        {
            string version = "No Target Framework found";

            _projectCount++;
            string coreVersion = null;
            string multipleVersions = null;
            string frameworkVersion = null;

            XmlDocument xmldoc = new XmlDocument();
            xmldoc.Load(projectFileName);
            XmlNamespaceManager mgr = new XmlNamespaceManager(xmldoc.NameTable);
            mgr.AddNamespace("x", "http://schemas.microsoft.com/developer/msbuild/2003");

            foreach (XmlNode item in xmldoc.GetElementsByTagName("TargetFramework"))
            {
                coreVersion = item.InnerText.ToString();
                version = coreVersion;
                _coreCount++;
            }

            foreach (XmlNode item in xmldoc.GetElementsByTagName("TargetFrameworks"))
            {
                multipleVersions = item.InnerText.ToString();
                version = multipleVersions;
                _multipleCount++;
            }

            foreach (XmlNode item in xmldoc.GetElementsByTagName("TargetFrameworkVersion"))
            {
                frameworkVersion = item.InnerText.ToString();
                version = frameworkVersion;
                _frameworkCount++;
            }

            if (coreVersion == null && frameworkVersion == null && multipleVersions == null) _noFrameworkFoundCount++;

            return version;
        }

        private static IEnumerable<string> ReportResults(string path, string projectType)
        {
            string projectSearchString = String.Format("*.{0}", projectType);
            foreach (FileInfo fi in new DirectoryInfo(path).GetFiles(projectSearchString))
            {
                string outstring;
                string projectName = fi.Name;
                string ver = GetVersionFromProjectFile(fi.FullName);
                outstring = String.Format("{0},{1}", projectName, ver);
                yield return outstring;
            }
        }
    }
}
