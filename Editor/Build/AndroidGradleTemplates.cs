using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Elora.SDK.Editor.Build
{
    public class AndroidGradleTemplates
    {
        public const string Folder = "Assets/Plugins/Android";

        private static readonly string[] Names = { "mainTemplate.gradle", "gradleTemplate.properties", "settingsTemplate.gradle" };

        public IReadOnlyList<string> Missing
        {
            get
            {
                List<string> missing = new List<string>();

                foreach (string name in Names)
                {
                    if (File.Exists(Path.Combine(Folder, name)) == false)
                    {
                        missing.Add(name);
                    }
                }

                return missing;
            }
        }

        public bool Create()
        {
            string source = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "Tools", "GradleTemplates");
            bool created = false;

            foreach (string name in Missing)
            {
                string template = Path.Combine(source, name);

                if (File.Exists(template) == false)
                {
                    continue;
                }

                Directory.CreateDirectory(Folder);
                File.Copy(template, Path.Combine(Folder, name));
                created = true;
            }

            if (created)
            {
                AssetDatabase.Refresh();
            }

            return created;
        }
    }
}
