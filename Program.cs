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

        private static int _projectCount = 0;
        private static int _coreCount = 0;
        private static int _frameworkCount = 0;
        private static int _multipleCount = 0;
        private static int _noFrameworkFoundCount = 0;

        // Defaults to the console; redirected to a file when --output/-o is used.
        private static TextWriter _output = Console.Out;

        static int Main(string[] args)
        {
            string outputPath = null;
            for (int i = 0; i < args.Length; i++) {
                string arg = args[i];
                if (arg == "-o" || arg == "--output") {
                    if (i + 1 >= args.Length) {
                        Console.Error.WriteLine("Missing file path after {0}.", arg);
                        return 1;
                    }
                    outputPath = args[++i];
                } else if (arg.StartsWith("--output=")) {
                    outputPath = arg.Substring("--output=".Length);
                    if (outputPath.Length == 0) {
                        Console.Error.WriteLine("Missing file path after --output=.");
                        return 1;
                    }
                } else {
                    Console.Error.WriteLine("Unknown argument: {0}", arg);
                    Console.Error.WriteLine("Usage: netcorever [-o|--output <file>]");
                    return 1;
                }
            }

            StreamWriter fileWriter = null;
            if (outputPath != null) {
                // Send the whole report (project lines and summary) to the file instead of stdout.
                try {
                    fileWriter = new StreamWriter(outputPath);
                } catch (Exception e) {
                    Console.Error.WriteLine(e.Message);
                    return 1;
                }
                _output = fileWriter;
            }

            bool failed = false;
            try {
                // Here's the algorithm:
                //  1. Find the project files (*.csproj, *.fsproj, *.vbproj) files in the current directory.
                //  2. Report on said files
                //  3. Get list of directories in current directory.
                //  4. For each directory, return to step 1. Recursively.


                // TODO: The following code (which determines the starting path) should optionally use a command-line option
                string path = Directory.GetCurrentDirectory();
                ReportOnCurrentDirectory(path, DefaultProjectTypes);
            } catch (Exception e) {
                _output.WriteLine(e.Message);
                failed = true;
            } finally {
                _output.WriteLine("{0} project(s) found.",_projectCount);
                _output.WriteLine("{0} .NET Core project(s) found",_coreCount);
                _output.WriteLine("{0} .NET Framework project(s) found",_frameworkCount);
                _output.WriteLine("{0} .NET Multi-framework project(s) found",_multipleCount);
                if (_noFrameworkFoundCount > 0) _output.WriteLine("{0} project(s) had No Framework found",_noFrameworkFoundCount);
                if (fileWriter != null) fileWriter.Dispose();
            }
            return failed ? 1 : 0;
        }

        private static void ReportOnCurrentDirectory(string path, IEnumerable<string> projectTypes)
        {
                // Search and report on project file(s) in the chosen path
                // TODO: Project type should be optional command-line switch
                foreach (string projectType in projectTypes)
                {
                    foreach (string pf in ReportResults(path, projectType))
                    {
                        _output.WriteLine(pf);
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
