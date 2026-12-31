using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Linq;


namespace netcorever
{
    class Program
    {
        private static readonly string[] DefaultProjectTypes = { "csproj", "fsproj", "vbproj" };
        private const string Usage = "Usage: netcorever [path | -p <path> | --path <path>]";

        private static int _projectCount = 0;
        private static int _coreCount = 0;
        private static int _frameworkCount = 0;
        private static int _multipleCount = 0;
        private static int _noFrameworkFoundCount = 0;

        static int Main(string[] args)
        {
            if (!TryParseStartingPath(args, out string path, out bool showHelp, out string errorMessage))
            {
                Console.Error.WriteLine(errorMessage);
                Console.Error.WriteLine(Usage);
                return 1;
            }

            if (showHelp)
            {
                Console.WriteLine(Usage);
                return 0;
            }

            try {

                // Here's the algorithm:
                //  1. Find the project files (*.csproj, *.fsproj, *.vbproj) in the starting directory.
                //  2. Report on said files
                //  3. Get list of directories in current directory.
                //  4. For each directory, return to step 1. Recursively.

                ReportOnCurrentDirectory(path, DefaultProjectTypes);
            } catch (Exception e) {
                Console.WriteLine(e.Message);
            } finally {
                Console.WriteLine("{0} project(s) found.",_projectCount);
                Console.WriteLine("{0} .NET Core project(s) found",_coreCount);
                Console.WriteLine("{0} .NET Framework project(s) found",_frameworkCount);
                Console.WriteLine("{0} .NET Multi-framework project(s) found",_multipleCount);
                if (_noFrameworkFoundCount > 0) Console.WriteLine("{0} project(s) had No Framework found",_noFrameworkFoundCount);
            }

            return 0;
        }

        private static bool TryParseStartingPath(
            string[] args,
            out string startingPath,
            out bool showHelp,
            out string errorMessage)
        {
            startingPath = null;
            showHelp = false;
            errorMessage = null;

            bool acceptOptions = true;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];

                if (acceptOptions && arg == "--")
                {
                    acceptOptions = false;
                    continue;
                }

                if (acceptOptions && (arg == "-h" || arg == "--help"))
                {
                    showHelp = true;
                    return true;
                }

                if (acceptOptions && (arg == "-p" || arg == "--path"))
                {
                    if (i + 1 >= args.Length)
                    {
                        errorMessage = $"Missing value for {arg}.";
                        return false;
                    }
                    if (startingPath != null)
                    {
                        errorMessage = "Only one starting path may be specified.";
                        return false;
                    }
                    startingPath = args[++i];
                    continue;
                }

                if (acceptOptions && arg.StartsWith("--path=", StringComparison.Ordinal))
                {
                    if (startingPath != null)
                    {
                        errorMessage = "Only one starting path may be specified.";
                        return false;
                    }
                    startingPath = arg.Substring("--path=".Length);
                    continue;
                }

                if (acceptOptions && arg.StartsWith("-", StringComparison.Ordinal) && arg.Length > 1)
                {
                    errorMessage = $"Unknown option: {arg}";
                    return false;
                }

                if (startingPath != null)
                {
                    errorMessage = $"Unexpected argument: {arg}";
                    return false;
                }

                startingPath = arg;
            }

            if (startingPath == null)
            {
                startingPath = Directory.GetCurrentDirectory();
                return true;
            }

            if (string.IsNullOrWhiteSpace(startingPath))
            {
                errorMessage = "Starting path cannot be empty.";
                return false;
            }

            try
            {
                startingPath = Path.GetFullPath(startingPath);
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            {
                errorMessage = $"Invalid starting path '{startingPath}': {e.Message}";
                return false;
            }

            if (File.Exists(startingPath))
            {
                errorMessage = $"Starting path is not a directory: {startingPath}";
                return false;
            }

            if (!Directory.Exists(startingPath))
            {
                errorMessage = $"Starting directory not found: {startingPath}";
                return false;
            }

            return true;
        }

        private static void ReportOnCurrentDirectory(string path, IEnumerable<string> projectTypes)
        {
                // Search and report on project file(s) in the chosen path
                // TODO: Project type should be optional command-line switch
                foreach (string projectType in projectTypes)
                {
                    foreach (string pf in ReportResults(path, projectType))
                    {
                        Console.WriteLine(pf);
                    }
                }
                DirectoryInfo d = new DirectoryInfo(path);
                
                foreach (DirectoryInfo di in d.GetDirectories())
                    ReportOnCurrentDirectory(di.FullName, projectTypes);
        }
        private static string GetVersionFromProjectFile(string projectFileName) {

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
                foreach (FileInfo fi in new DirectoryInfo(path).GetFiles(projectSearchString)) {
                    string outstring;
                    string projectName = fi.Name;
                    string ver = GetVersionFromProjectFile(fi.FullName);
                    outstring = String.Format("{0},{1}",projectName,ver);
                    yield return outstring;
                }
        }

    }
}
