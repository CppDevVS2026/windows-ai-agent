using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace GtaVModTools
{
    /// <summary>
    /// Reconstructs C# source code from .NET assembly metadata using System.Reflection.
    /// Generates compilable C# with type signatures, members, and attributes.
    /// </summary>
    public class CSharpReconstructor
    {
        public static string ReconstructAssembly(Assembly assembly)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("// ============================================================");
            sb.AppendFormat("// Decompiled from: {0}", assembly.GetName().Name);
            sb.AppendLine();
            sb.AppendFormat("// Assembly version: {0}", assembly.GetName().Version);
            sb.AppendLine();
            sb.AppendLine("// Decompiled by GTA V Mod Tools (native Windows 10 decompiler)");
            sb.AppendLine("// ============================================================");
            sb.AppendLine();

            // Collect using statements
            HashSet<string> namespaces = new HashSet<string>();
            namespaces.Add("System");
            namespaces.Add("System.Collections.Generic");

            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = Array.FindAll(ex.Types, t => t != null); }

            foreach (Type t in types)
            {
                CollectNamespaces(t, namespaces);
            }

            List<string> sortedNs = new List<string>(namespaces);
            sortedNs.Sort();
            foreach (string ns in sortedNs)
            {
                sb.AppendFormat("using {0};", ns);
                sb.AppendLine();
            }
            sb.AppendLine();

            // Group types by namespace
            Dictionary<string, List<Type>> byNamespace = new Dictionary<string, List<Type>>();
            foreach (Type t in types)
            {
                if (t.IsNested) continue; // handled inside parent
                string ns = t.Namespace ?? "";
                if (!byNamespace.ContainsKey(ns))
                    byNamespace[ns] = new List<Type>();
                byNamespace[ns].Add(t);
            }

            List<string> nsKeys = new List<string>(byNamespace.Keys);
            nsKeys.Sort();

            foreach (string ns in nsKeys)
            {
                if (!string.IsNullOrEmpty(ns))
                {
                    sb.AppendFormat("namespace {0}", ns);
                    sb.AppendLine();
                    sb.AppendLine("{");
                }

                string indent = string.IsNullOrEmpty(ns) ? "" : "    ";
                foreach (Type t in byNamespace[ns])
                {
                    ReconstructType(t, sb, indent);
                    sb.AppendLine();
                }

                if (!string.IsNullOrEmpty(ns))
                {
                    sb.AppendLine("}");
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        public static string ReconstructType(Type type)
        {
            StringBuilder sb = new StringBuilder();
            ReconstructType(type, sb, "");
            return sb.ToString();
        }

        private static void ReconstructType(Type type, StringBuilder sb, string indent)
        {
            // Custom attributes
            WriteAttributes(type, sb, indent);

            // Type declaration
            sb.Append(indent);
            sb.Append(GetAccessModifier(type));

            if (type.IsEnum)
            {
                sb.AppendFormat("enum {0}", GetTypeName(type));
                Type underlying = Enum.GetUnderlyingType(type);
                if (underlying != typeof(int))
                    sb.AppendFormat(" : {0}", FormatCSharpType(underlying));
                sb.AppendLine();
                sb.AppendFormat("{0}{{", indent);
                sb.AppendLine();

                string[] names = Enum.GetNames(type);
                Array values = Enum.GetValues(type);
                for (int i = 0; i < names.Length; i++)
                {
                    sb.AppendFormat("{0}    {1} = {2}{3}",
                        indent, names[i],
                        Convert.ChangeType(values.GetValue(i), underlying),
                        i < names.Length - 1 ? "," : "");
                    sb.AppendLine();
                }

                sb.AppendFormat("{0}}}", indent);
                sb.AppendLine();
                return;
            }

            if (type.IsInterface)
            {
                sb.Append("interface ");
            }
            else if (type.IsValueType && !type.IsPrimitive)
            {
                if (type.IsAbstract) sb.Append("abstract ");
                sb.Append("struct ");
            }
            else
            {
                if (type.IsAbstract && type.IsSealed) sb.Append("static ");
                else if (type.IsAbstract) sb.Append("abstract ");
                else if (type.IsSealed) sb.Append("sealed ");
                sb.Append("class ");
            }

            sb.Append(GetTypeName(type));

            // Base type and interfaces
            List<string> bases = new List<string>();
            if (type.BaseType != null && type.BaseType != typeof(object) &&
                type.BaseType != typeof(ValueType) && type.BaseType != typeof(Enum))
            {
                bases.Add(FormatCSharpType(type.BaseType));
            }
            foreach (Type iface in type.GetInterfaces())
            {
                // Only include directly implemented interfaces
                if (type.BaseType != null && Array.IndexOf(type.BaseType.GetInterfaces(), iface) >= 0)
                    continue;
                bases.Add(FormatCSharpType(iface));
            }
            if (bases.Count > 0)
            {
                sb.Append(" : ");
                sb.Append(string.Join(", ", bases.ToArray()));
            }

            sb.AppendLine();
            sb.AppendFormat("{0}{{", indent);
            sb.AppendLine();

            string memberIndent = indent + "    ";

            // Fields
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            bool hasMembers = false;
            foreach (FieldInfo field in fields)
            {
                if (field.IsSpecialName) continue;
                WriteAttributes(field, sb, memberIndent);
                sb.Append(memberIndent);
                sb.Append(GetFieldModifiers(field));
                sb.AppendFormat("{0} {1};", FormatCSharpType(field.FieldType), field.Name);
                sb.AppendLine();
                hasMembers = true;
            }

            if (hasMembers) sb.AppendLine();

            // Properties
            PropertyInfo[] props = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (PropertyInfo prop in props)
            {
                WriteAttributes(prop, sb, memberIndent);
                sb.Append(memberIndent);
                MethodInfo getter = prop.GetGetMethod(true);
                MethodInfo setter = prop.GetSetMethod(true);
                MethodInfo accessor = getter ?? setter;
                if (accessor != null)
                    sb.Append(GetMethodModifiers(accessor));
                sb.AppendFormat("{0} {1} {{ ", FormatCSharpType(prop.PropertyType), prop.Name);
                if (getter != null) sb.Append("get; ");
                if (setter != null) sb.Append("set; ");
                sb.AppendLine("}");
            }

            if (props.Length > 0) sb.AppendLine();

            // Events
            EventInfo[] events = type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (EventInfo ev in events)
            {
                sb.Append(memberIndent);
                MethodInfo addMethod = ev.GetAddMethod(true);
                if (addMethod != null)
                    sb.Append(GetMethodModifiers(addMethod));
                sb.AppendFormat("event {0} {1};", FormatCSharpType(ev.EventHandlerType), ev.Name);
                sb.AppendLine();
            }
            if (events.Length > 0) sb.AppendLine();

            // Constructors
            ConstructorInfo[] ctors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (ConstructorInfo ctor in ctors)
            {
                WriteAttributes(ctor, sb, memberIndent);
                sb.Append(memberIndent);
                sb.Append(GetMethodModifiers(ctor));
                sb.AppendFormat("{0}(", ctor.IsStatic ? ".cctor" : GetTypeName(type));
                WriteParameters(ctor.GetParameters(), sb);
                sb.AppendLine(")");
                sb.AppendFormat("{0}{{", memberIndent);
                sb.AppendLine();
                sb.AppendFormat("{0}    throw new NotImplementedException(); // decompiled stub", memberIndent);
                sb.AppendLine();
                sb.AppendFormat("{0}}}", memberIndent);
                sb.AppendLine();
                sb.AppendLine();
            }

            // Methods
            MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            foreach (MethodInfo method in methods)
            {
                if (method.IsSpecialName) continue; // skip property/event accessors
                WriteAttributes(method, sb, memberIndent);
                sb.Append(memberIndent);
                sb.Append(GetMethodModifiers(method));
                sb.AppendFormat("{0} {1}", FormatCSharpType(method.ReturnType), method.Name);

                // Generic parameters
                if (method.IsGenericMethod)
                {
                    Type[] gargs = method.GetGenericArguments();
                    sb.Append("<");
                    for (int i = 0; i < gargs.Length; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        sb.Append(gargs[i].Name);
                    }
                    sb.Append(">");
                }

                sb.Append("(");
                WriteParameters(method.GetParameters(), sb);
                sb.AppendLine(")");
                if (type.IsInterface || method.IsAbstract)
                {
                    // Remove the newline and add semicolon
                    sb.Length -= Environment.NewLine.Length;
                    sb.AppendLine(";");
                }
                else
                {
                    sb.AppendFormat("{0}{{", memberIndent);
                    sb.AppendLine();
                    sb.AppendFormat("{0}    throw new NotImplementedException(); // decompiled stub", memberIndent);
                    sb.AppendLine();
                    sb.AppendFormat("{0}}}", memberIndent);
                    sb.AppendLine();
                }
                sb.AppendLine();
            }

            // Nested types
            Type[] nestedTypes = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly);
            foreach (Type nested in nestedTypes)
            {
                ReconstructType(nested, sb, memberIndent);
                sb.AppendLine();
            }

            sb.AppendFormat("{0}}}", indent);
            sb.AppendLine();
        }

        public static string ReconstructMethod(MethodBase method)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(GetMethodModifiers(method));

            MethodInfo mi = method as MethodInfo;
            if (mi != null)
            {
                sb.AppendFormat("{0} {1}", FormatCSharpType(mi.ReturnType), mi.Name);
            }
            else if (method is ConstructorInfo)
            {
                sb.Append(GetTypeName(method.DeclaringType));
            }

            sb.Append("(");
            WriteParameters(method.GetParameters(), sb);
            sb.AppendLine(")");
            sb.AppendLine("{");

            // Try to reconstruct body from IL
            MethodBody body = method.GetMethodBody();
            if (body != null)
            {
                sb.AppendLine("    // --- IL Disassembly ---");
                string il = ILDisassembler.Disassemble(method);
                foreach (string line in il.Split('\n'))
                {
                    if (line.Trim().Length > 0)
                    {
                        sb.AppendFormat("    // {0}", line.TrimEnd());
                        sb.AppendLine();
                    }
                }
                sb.AppendLine();
                sb.AppendLine("    throw new NotImplementedException();");
            }
            else
            {
                sb.AppendLine("    // Method has no body");
            }

            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void WriteParameters(ParameterInfo[] parms, StringBuilder sb)
        {
            for (int i = 0; i < parms.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                ParameterInfo p = parms[i];

                if (p.IsOut) sb.Append("out ");
                else if (p.ParameterType.IsByRef) sb.Append("ref ");

                Type pType = p.ParameterType;
                if (pType.IsByRef) pType = pType.GetElementType();

                bool isParams = p.GetCustomAttributes(typeof(ParamArrayAttribute), false).Length > 0;
                if (isParams) sb.Append("params ");

                sb.AppendFormat("{0} {1}", FormatCSharpType(pType), p.Name ?? ("arg" + i));

                if (p.HasDefaultValue)
                {
                    sb.Append(" = ");
                    if (p.DefaultValue == null)
                        sb.Append("null");
                    else if (p.DefaultValue is string)
                        sb.AppendFormat("\"{0}\"", p.DefaultValue);
                    else if (p.DefaultValue is bool)
                        sb.Append((bool)p.DefaultValue ? "true" : "false");
                    else
                        sb.Append(p.DefaultValue);
                }
            }
        }

        private static void WriteAttributes(MemberInfo member, StringBuilder sb, string indent)
        {
            try
            {
                object[] attrs = member.GetCustomAttributes(false);
                foreach (object attr in attrs)
                {
                    Type attrType = attr.GetType();
                    string name = attrType.Name;
                    if (name.EndsWith("Attribute"))
                        name = name.Substring(0, name.Length - 9);
                    if (name == "Serializable" || name == "CompilerGenerated") continue;
                    sb.AppendFormat("{0}[{1}]", indent, name);
                    sb.AppendLine();
                }
            }
            catch { /* ignore attribute loading errors */ }
        }

        public static string FormatCSharpType(Type type)
        {
            if (type == null) return "void";
            if (type == typeof(void)) return "void";
            if (type == typeof(int)) return "int";
            if (type == typeof(long)) return "long";
            if (type == typeof(short)) return "short";
            if (type == typeof(byte)) return "byte";
            if (type == typeof(sbyte)) return "sbyte";
            if (type == typeof(uint)) return "uint";
            if (type == typeof(ulong)) return "ulong";
            if (type == typeof(ushort)) return "ushort";
            if (type == typeof(float)) return "float";
            if (type == typeof(double)) return "double";
            if (type == typeof(decimal)) return "decimal";
            if (type == typeof(bool)) return "bool";
            if (type == typeof(char)) return "char";
            if (type == typeof(string)) return "string";
            if (type == typeof(object)) return "object";

            if (type.IsArray)
            {
                int rank = type.GetArrayRank();
                string brackets = rank == 1 ? "[]" : "[" + new string(',', rank - 1) + "]";
                return FormatCSharpType(type.GetElementType()) + brackets;
            }

            if (type.IsByRef)
                return FormatCSharpType(type.GetElementType());

            if (type.IsPointer)
                return FormatCSharpType(type.GetElementType()) + "*";

            if (type.IsGenericParameter)
                return type.Name;

            if (type.IsGenericType)
            {
                Type def = type.GetGenericTypeDefinition();
                if (def == typeof(Nullable<>))
                    return FormatCSharpType(type.GetGenericArguments()[0]) + "?";

                string name = type.Name;
                int idx = name.IndexOf('`');
                if (idx > 0) name = name.Substring(0, idx);

                Type[] args = type.GetGenericArguments();
                StringBuilder sb = new StringBuilder();
                sb.Append(name);
                sb.Append("<");
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(FormatCSharpType(args[i]));
                }
                sb.Append(">");
                return sb.ToString();
            }

            return type.Name;
        }

        private static string GetTypeName(Type type)
        {
            string name = type.Name;
            if (type.IsGenericType)
            {
                int idx = name.IndexOf('`');
                if (idx > 0) name = name.Substring(0, idx);
                Type[] args = type.GetGenericArguments();
                StringBuilder sb = new StringBuilder(name);
                sb.Append("<");
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(args[i].Name);
                }
                sb.Append(">");
                return sb.ToString();
            }
            return name;
        }

        private static string GetAccessModifier(Type type)
        {
            if (type.IsNested)
            {
                if (type.IsNestedPublic) return "public ";
                if (type.IsNestedPrivate) return "private ";
                if (type.IsNestedFamily) return "protected ";
                if (type.IsNestedAssembly) return "internal ";
                if (type.IsNestedFamORAssem) return "protected internal ";
                return "";
            }
            return type.IsPublic ? "public " : "internal ";
        }

        private static string GetFieldModifiers(FieldInfo field)
        {
            StringBuilder sb = new StringBuilder();
            if (field.IsPublic) sb.Append("public ");
            else if (field.IsPrivate) sb.Append("private ");
            else if (field.IsFamily) sb.Append("protected ");
            else if (field.IsAssembly) sb.Append("internal ");
            else if (field.IsFamilyOrAssembly) sb.Append("protected internal ");

            if (field.IsLiteral) sb.Append("const ");
            else
            {
                if (field.IsStatic) sb.Append("static ");
                if (field.IsInitOnly) sb.Append("readonly ");
            }
            return sb.ToString();
        }

        private static string GetMethodModifiers(MethodBase method)
        {
            StringBuilder sb = new StringBuilder();
            if (method.IsPublic) sb.Append("public ");
            else if (method.IsPrivate) sb.Append("private ");
            else if (method.IsFamily) sb.Append("protected ");
            else if (method.IsAssembly) sb.Append("internal ");
            else if (method.IsFamilyOrAssembly) sb.Append("protected internal ");

            if (method.IsStatic) sb.Append("static ");
            if (method.IsAbstract) sb.Append("abstract ");
            else if (method.IsVirtual && !method.IsFinal) sb.Append("virtual ");
            if (method.IsFinal && method.IsVirtual) sb.Append("sealed override ");

            return sb.ToString();
        }

        private static void CollectNamespaces(Type type, HashSet<string> namespaces)
        {
            if (type.Namespace != null)
                namespaces.Add(type.Namespace);
            if (type.BaseType != null && type.BaseType.Namespace != null)
                namespaces.Add(type.BaseType.Namespace);
            foreach (Type iface in type.GetInterfaces())
            {
                if (iface.Namespace != null)
                    namespaces.Add(iface.Namespace);
            }
        }
    }
}
