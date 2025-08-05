using CodeAnalysis.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeAnalysis.Core
{
    public class MethodCallAnalyzer(SemanticModel semanticModel, HashSet<string> allAssemblyNames) : CSharpSyntaxWalker
    {
        private readonly string[] noRecordMethodNames = [
            "GetCacheAsync",
            "GetCacheType",
            "GetAllAsync",
            "GetKey",
            "GetParamsByKey",
            "GetSession",
            "UpdateAsync",
            "HasCache",
            "ToJson",
            "Timeout",
            "Success",
            "Error"
            ];
        /// <summary>
        /// 返回值 呈现的字符串格式
        /// 省略冗余：尽量减少命名空间和类的限定前缀。
        /// 保持唯一性：确保生成的名称在当前上下文中是唯一且可解析的
        /// </summary>
        private readonly static SymbolDisplayFormat? ReturnDisplayFormat = SymbolDisplayFormat.MinimallyQualifiedFormat;
        /// <summary>
        /// 生成的关联关系
        /// </summary>
        public List<MethodRelationView> MethodCalls { get; } = [];
        /// <summary>
        /// 访问语法树中的调用表达式（方法调用），并记录公共方法之间的调用关系。
        /// </summary>
        /// <param name="node">语法树中的调用表达式节点。</param>
        public override void VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            MethodRelationView? methodRelationView = null;
            // 获取被调用、调用者方法的符号 并 检查是否有效
            var caller = semanticModel.GetEnclosingSymbol(node.SpanStart) as IMethodSymbol;
            var callee = semanticModel.GetSymbolInfo(node).Symbol as IMethodSymbol;

            if (callee == null || caller == null)
            {
                base.VisitInvocationExpression(node);
                return;
            }
            if (!IsMethodInProject(callee, caller) || HasFilterMethod(callee, caller))
            {
                // 继续访问语法树中的其他节点
                base.VisitInvocationExpression(node);
                return;
            }
            // 被调用者，需要分情况讨论。若是虚方法需要解析出所有重写，若不是走正常流程
            if (callee.IsVirtual || (callee.IsAbstract && callee.ContainingType.TypeKind != TypeKind.Interface))
            {
                foreach (var implementation in GetMethodImplementations(callee))
                {
                    // 获取实际的实现方法的符号
                    if (implementation is IMethodSymbol implementationSymbol && IsPublicMethod(implementationSymbol))
                    {
                        methodRelationView = SetMethodRelationView(caller, implementationSymbol);
                    }
                }
            }
            else
            {
                // 获取symbol所处程序集
                var assemblyName = callee.ContainingAssembly.Name;
                if (!assemblyName.Contains("Common"))
                {
                    // 将方法调用关系添加到记录列表中
                    methodRelationView = SetMethodRelationView(caller, callee);
                }
            }
            // 判断调用者与被调用者是否相同，如果相同，不进行记录
            if (methodRelationView != null && !methodRelationView.AreCallerAndCalleeEqual())
            {
                MethodCalls.Add(methodRelationView!);
            }
            // 继续访问语法树中的其他节点
            base.VisitInvocationExpression(node);
        }
        /// <summary>
        /// 补充MethodRelation表字段赋值
        /// </summary>
        /// <param name="callerMethodSymbol">调用者方法符号</param>
        /// <param name="calleeMethodSymbol">被调用者方法符号</param>
        /// <returns></returns>
        private static MethodRelationView SetMethodRelationView(IMethodSymbol? callerMethodSymbol, IMethodSymbol? calleeMethodSymbol)
        {
            MethodRelationView methodRelationInfo = new();
            MethodDictionaryInfo? caller = null;
            MethodDictionaryInfo? callee = null;
            if (callerMethodSymbol != null)
            {
                caller = new MethodDictionaryInfo();
                // 获取命名空间
                caller.NameSpace = callerMethodSymbol.ContainingNamespace.ToDisplayString();
                // 获取类名
                caller.ClassName = GetClassOrInterfaceName(callerMethodSymbol);
                // 获取方法名
                caller.MethodName = callerMethodSymbol.Name;
                // 获取参数列表
                caller.Parameters = string.Join(", ", callerMethodSymbol.Parameters.Select(p => $"{p.Type.Name}"));
                // 获取返回类型
                caller.ReturnType = GetReturnType(callerMethodSymbol);
            }
            if (calleeMethodSymbol != null)
            {
                callee = new MethodDictionaryInfo();
                // 获取命名空间
                callee.NameSpace = calleeMethodSymbol.ContainingNamespace.ToDisplayString();
                // 获取类名
                callee.ClassName = GetClassOrInterfaceName(calleeMethodSymbol);
                // 获取方法名
                callee.MethodName = calleeMethodSymbol.Name;
                // 获取参数列表
                callee.Parameters = string.Join(", ", calleeMethodSymbol.Parameters.Select(p => $"{p.Type.Name}"));
                // 获取返回类型
                callee.ReturnType = GetReturnType(calleeMethodSymbol);
            }
            return new MethodRelationView
            {
                Caller = caller,
                Callee = callee
            };
        }

        /// <summary>
        /// 获取方法的返回类型，如果是 Task<T>，则返回 T 类型
        /// </summary>
        /// <param name="methodSymbol">方法编译</param>
        /// <returns></returns>
        private static string GetReturnType(IMethodSymbol methodSymbol)
        {
            var returnType = methodSymbol.ReturnType;

            // 检查是否为泛型类型 Task<T>
            if (returnType is INamedTypeSymbol namedTypeSymbol && namedTypeSymbol.IsGenericType && namedTypeSymbol.Name == "Task")
            {
                // 获取 Task<T> 中的 T 类型
                var taskResultType = namedTypeSymbol.TypeArguments.FirstOrDefault();
                return taskResultType?.ToDisplayString(ReturnDisplayFormat) ?? "void";
            }
            // 非 Task<T> 的返回类型
            return returnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        }

        /// <summary>
        /// 如果类存在接口则使用接口名（解决使用 this. 调用本类公共方法时，记录的是类名的问题，方便查找）
        /// </summary>
        /// <param name="symbol">被调用的方法符号</param>
        /// <returns>被调用者的名称</returns>
        private static string GetClassOrInterfaceName(IMethodSymbol symbol)
        {
            var containingType = symbol.ContainingType;
            // 控制器始终使用类名
            var interfaceType = containingType.Name.Contains("Controller") ? null : containingType.AllInterfaces.FirstOrDefault();
            return interfaceType?.Name ?? containingType.Name;
        }

        /// <summary>
        /// 过滤一些不做记录的方法
        /// </summary>
        /// <param name="symbol"></param>
        /// <param name="caller"></param>
        /// <returns></returns>
        private bool HasFilterMethod(IMethodSymbol symbol, IMethodSymbol caller) => noRecordMethodNames.Contains(symbol.Name) || noRecordMethodNames.Contains(caller.Name);
        /// <summary>
        /// 检查方法访问修饰符是否是public
        /// </summary>
        /// <param name="methodSymbol"></param>
        /// <returns></returns>
        private static bool IsPublicMethod(IMethodSymbol methodSymbol) => methodSymbol.DeclaredAccessibility == Accessibility.Public;
        /// <summary>
        /// 检查方法是否属于本项目
        /// </summary>
        /// <param name="methodSymbol"></param>
        /// <returns></returns>
        private bool IsMethodInProject(IMethodSymbol symbol, IMethodSymbol caller) => allAssemblyNames.Contains(symbol.ContainingAssembly.Name) && allAssemblyNames.Contains(caller.ContainingAssembly.Name);
        private ISymbol[] GetMethodImplementations(IMethodSymbol methodSymbol)
        {
            // 获取所有的类型符号（遍历项目中所有的类型）
            // 查找每个类型中是否有方法实现
            var implementations = semanticModel.Compilation.GetSymbolsWithName(symbol => true).OfType<INamedTypeSymbol>()
                .SelectMany(type =>
                type.GetMembers().OfType<IMethodSymbol>().Where((member) => member.IsOverride && member.OverriddenMethod == methodSymbol))
                .ToArray();

            return implementations;
        }
    }

}
