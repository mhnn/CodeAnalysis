using CodeAnalysis.Model;
using CodeAnalysis.Until;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Spectre.Console;

namespace CodeAnalysis.Core
{
    internal class Analyzer(string path)
    {

        /// <summary>
        /// 获取方法调用关系
        /// </summary>
        /// <returns></returns>
        public async Task<List<MethodRelationView>> GetMethodCalls()
        {
            var methodCalls = new List<MethodRelationView>();
            var (projectAssemblyNames, analyzeAssemblies) = await LoadSolution();
            Console.WriteLine("\n程序集过滤完成！开始遍历程序集并记录调用链...\n\n");

            for (int i = 0; i < analyzeAssemblies.Length; i++)
            {
                var project = analyzeAssemblies[i];
                // 更新外层进度
                Utility.DisplayProgress(i, analyzeAssemblies.Length, $"分析程序集中，当前程序集：{project.AssemblyName}", 1);
                // document，即CS后缀文件
                var documents = project.Documents.Where(m=> m.Name != null && !m.Name.Contains(".NETCoreApp")).ToArray();
                for (int j = 0; j < documents.Length; j++)
                {
                    var document = documents[j];
                    // API程序集只分析Controller文件
                    if (project.AssemblyName == "Medical.API" && (!document.FilePath?.Contains("Controller") ?? false))
                    {
                        continue;
                    }
                    // 更新内层进度
                    Utility.DisplayProgress(j, documents.Length, $"分析代码文件中，当前代码文件：{document.Name}");

                    var analyzer = await AnalyzeCSharpFile(projectAssemblyNames, project, document);
                    if (analyzer != null)
                    {
                        methodCalls.AddRange(analyzer.MethodCalls);
                    }                   
                }
            }
            Console.WriteLine("\n\n遍历程序集并记录调用链已完成！");
            return methodCalls;
        }
        /// <summary>
        /// 加载解决方案
        /// </summary>
        /// <returns></returns>
        private async Task<(HashSet<string> projectAssemblyNames, Project[] analyzeAssemblies)> LoadSolution()
        {
            // 定义都需要遍历哪些程序集
            string[] patterns = ["Medical.API", "Medical.Service", "Medical.Data"];
            Console.WriteLine("\n初始化MSBuild...");
            MSBuildLocator.RegisterDefaults();
            Console.WriteLine("\nMSBuild初始化完成！加载解决方案...");
            var workspace = MSBuildWorkspace.Create();
            var solution = await workspace.OpenSolutionAsync(path);
            Console.WriteLine("\n解决方案已加载完毕！过滤需分析的程序集...");
            var projectAssemblyNames = solution.Projects.Select(p => p.AssemblyName).ToHashSet();
            // 过滤出需要遍历的程序集
            var analyzeAssemblies = solution.Projects.Where(m => !m.AssemblyName.Contains(".Interface") && patterns.Any(m.AssemblyName.StartsWith)).ToArray();
            return (projectAssemblyNames, analyzeAssemblies);
        }
        /// <summary>
        /// 分析文件
        /// </summary>
        /// <param name="allAssemblyNames">项目所有程序集名称集合</param>
        /// <param name="project">文件所属程序集</param>
        /// <param name="document">文件</param>
        /// <returns></returns>
        private static async Task<MethodCallAnalyzer> AnalyzeCSharpFile(HashSet<string> allAssemblyNames, Project project, Document document)
        {
            // 语法树，是一颗描述源代码结构的树，可以通过它获取源代码的结构信息，如命名空间、类、方法、属性等
            var tree = await document.GetSyntaxTreeAsync();
            if (tree == null) return null!;
            // 编译，将源代码编译成可执行的代码
            var compilation = await project.GetCompilationAsync();
            // 语义模型，提供了源代码的语义信息，如类型、成员、方法等
            var semanticModel = compilation!.GetSemanticModel(tree);
            // 获取语法树的根节点
            var root = await tree.GetRootAsync();
            // 继承CSharpSyntaxWalker类，重写VisitInvocationExpression方法，实现对语法树中的调用表达式的访问
            var analyzer = new MethodCallAnalyzer(semanticModel, allAssemblyNames);
            // 递归遍历语法树中每个节点，调用相应的Visit方法
            analyzer.Visit(root);
            return analyzer;
        }
    }
}
