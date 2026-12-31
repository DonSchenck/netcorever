using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Text.Json;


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

        private record Project(string Name, string Version);

        static void Main(string[] args)
        {
            var projects = args.Contains("--json") ? new List<Project>() : null;
            try {

                // Here's the algorithm:
                //  1. Find the project files (*.csproj, *.fsproj, *.vbproj) files in the current directory.
                //  2. Report on said files
                //  3. Get list of directories in current directory.
                //  4. For each directory, return to step 1. Recursively.


                // TODO: The following code (which determines the starting path) should optionally use a command-line option
                string path = Directory.GetCurrentDirectory();
                ReportOnCurrentDirectory(path, DefaultProjectTypes, projects);
                if (projects != null)
                {
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        Projects = projects,
                        Summary = new
                        {
                            Total = _projectCount,
                            Core = _coreCount,
                            Framework = _frameworkCount,
                            Multiple = _multipleCount,
                            NoFramework = _noFrameworkFoundCount
                        }
                    }));
                    return;
                }
            } catch (Exception e) {
                if (projects != null)
                {
                    Console.Error.WriteLine(e.Message);
                    Environment.ExitCode = 1;
                    return;
                }
                Console.WriteLine(e.Message);
            }

            PrintSummary();
        }

        private static void PrintSummary()
        {
            Console.WriteLine("{0} project(s) found.",_projectCount);
            Console.WriteLine("{0} .NET Core project(s) found",_coreCount);
            Console.WriteLine("{0} .NET Framework project(s) found",_frameworkCount);
            Console.WriteLine("{0} .NET Multi-framework project(s) found",_multipleCount);
            if (_noFrameworkFoundCount > 0) Console.WriteLine("{0} project(s) had No Framework found",_noFrameworkFoundCount);
        }

        private static void ReportOnCurrentDirectory(string path, IEnumerable<string> projectTypes, List<Project> projects)
        {
                // Search and report on project file(s) in the chosen path
                // TODO: Project type should be optional command-line switch
                foreach (string projectType in projectTypes)
                {
                    foreach (Project project in ReportResults(path, projectType))
                    {
                        if (projects == null)
                            Console.WriteLine("{0},{1}", project.Name, project.Version);
                        else
                            projects.Add(project);
                    }
                }
                DirectoryInfo d = new DirectoryInfo(path);
                
                foreach (DirectoryInfo di in d.GetDirectories())
                    ReportOnCurrentDirectory(di.FullName, projectTypes, projects);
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
        private static IEnumerable<Project> ReportResults(string path, string projectType)
        {
                string projectSearchString = String.Format("*.{0}", projectType);
                foreach (FileInfo fi in new DirectoryInfo(path).GetFiles(projectSearchString)) {
                    yield return new Project(fi.Name, GetVersionFromProjectFile(fi.FullName));
                }
        }

    }
}
