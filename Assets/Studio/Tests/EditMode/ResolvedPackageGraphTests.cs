using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace UnityStudio.Tests.EditMode
{
    public sealed class ResolvedPackageGraphTests
    {
        [Test]
        public void ReportResolvedPublicPackageGraph()
        {
            const string path = "Packages/packages-lock.json";
            Assert.IsTrue(File.Exists(path));
            string content = File.ReadAllText(path);
            foreach (string name in new[] { "com.matpom.vehicles", "com.matpom.imaging", "com.unity.ai.inference" })
                StringAssert.Contains("\"" + name + "\"", content);
            foreach (Match match in Regex.Matches(content, @"https?://[^""\s]+"))
            {
                var uri = new Uri(match.Value);
                Assert.IsTrue(uri.Host == "github.com" || uri.Host == "packages.unity.com");
                Assert.IsTrue(string.IsNullOrEmpty(uri.UserInfo));
                Assert.IsTrue(string.IsNullOrEmpty(uri.Query) || (uri.Host == "github.com" && Regex.IsMatch(uri.Query, @"^\?path=/Packages/com\.matpom\.[a-z-]+$")));
            }
            Debug.Log("STUDIO_RESOLVED_UPM_GRAPH_BEGIN:" + Convert.ToBase64String(File.ReadAllBytes(path)) + ":STUDIO_RESOLVED_UPM_GRAPH_END");
        }
    }
}
