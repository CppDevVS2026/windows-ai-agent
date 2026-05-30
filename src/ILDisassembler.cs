using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;

namespace GtaVModTools
{
    /// <summary>
    /// Disassembles IL bytecode from .NET method bodies into readable text.
    /// Uses only native System.Reflection.Emit.OpCodes — no external dependencies.
    /// </summary>
    public class ILDisassembler
    {
        private static readonly Dictionary<short, OpCode> _opcodeMap;

        static ILDisassembler()
        {
            _opcodeMap = new Dictionary<short, OpCode>();
            foreach (FieldInfo fi in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (fi.FieldType == typeof(OpCode))
                {
                    OpCode op = (OpCode)fi.GetValue(null);
                    _opcodeMap[op.Value] = op;
                }
            }
        }

        public static string Disassemble(MethodBase method)
        {
            MethodBody body = method.GetMethodBody();
            if (body == null)
                return "// Method has no body (abstract, extern, or native)";

            byte[] il = body.GetILAsByteArray();
            if (il == null || il.Length == 0)
                return "// Empty method body";

            Module module = method.Module;
            StringBuilder sb = new StringBuilder();

            // Local variables
            var locals = body.LocalVariables;
            if (locals.Count > 0)
            {
                sb.AppendLine(".locals init (");
                for (int i = 0; i < locals.Count; i++)
                {
                    sb.AppendFormat("    [{0}] {1}{2}",
                        locals[i].LocalIndex,
                        FormatType(locals[i].LocalType),
                        i < locals.Count - 1 ? "," : "");
                    sb.AppendLine();
                }
                sb.AppendLine(")");
                sb.AppendLine();
            }

            // Max stack
            sb.AppendFormat(".maxstack {0}", body.MaxStackSize);
            sb.AppendLine();
            sb.AppendLine();

            // Exception handlers
            var handlers = body.ExceptionHandlingClauses;
            if (handlers.Count > 0)
            {
                sb.AppendLine("// Exception handlers:");
                foreach (var eh in handlers)
                {
                    sb.AppendFormat("//   try IL_{0:X4}-IL_{1:X4}",
                        eh.TryOffset, eh.TryOffset + eh.TryLength);
                    sb.AppendLine();
                    if (eh.Flags == ExceptionHandlingClauseOptions.Clause)
                    {
                        sb.AppendFormat("//   catch ({0}) IL_{1:X4}-IL_{2:X4}",
                            FormatType(eh.CatchType),
                            eh.HandlerOffset, eh.HandlerOffset + eh.HandlerLength);
                    }
                    else if (eh.Flags == ExceptionHandlingClauseOptions.Finally)
                    {
                        sb.AppendFormat("//   finally IL_{0:X4}-IL_{1:X4}",
                            eh.HandlerOffset, eh.HandlerOffset + eh.HandlerLength);
                    }
                    sb.AppendLine();
                }
                sb.AppendLine();
            }

            // Decode IL instructions
            int offset = 0;
            while (offset < il.Length)
            {
                int instrOffset = offset;
                OpCode opcode;
                if (il[offset] == 0xFE && offset + 1 < il.Length)
                {
                    short val = (short)(0xFE00 | il[offset + 1]);
                    if (!_opcodeMap.TryGetValue(val, out opcode))
                    {
                        sb.AppendFormat("IL_{0:X4}: <unknown 0xFE 0x{1:X2}>", instrOffset, il[offset + 1]);
                        sb.AppendLine();
                        offset += 2;
                        continue;
                    }
                    offset += 2;
                }
                else
                {
                    short val = il[offset];
                    if (!_opcodeMap.TryGetValue(val, out opcode))
                    {
                        sb.AppendFormat("IL_{0:X4}: <unknown 0x{1:X2}>", instrOffset, il[offset]);
                        sb.AppendLine();
                        offset++;
                        continue;
                    }
                    offset++;
                }

                sb.AppendFormat("IL_{0:X4}: {1,-16}", instrOffset, opcode.Name);

                // Read operand based on operand type
                switch (opcode.OperandType)
                {
                    case OperandType.InlineNone:
                        break;

                    case OperandType.ShortInlineBrTarget:
                        if (offset < il.Length)
                        {
                            int target = offset + 1 + (sbyte)il[offset];
                            sb.AppendFormat("IL_{0:X4}", target);
                            offset++;
                        }
                        break;

                    case OperandType.InlineBrTarget:
                        if (offset + 3 < il.Length)
                        {
                            int target = offset + 4 + BitConverter.ToInt32(il, offset);
                            sb.AppendFormat("IL_{0:X4}", target);
                            offset += 4;
                        }
                        break;

                    case OperandType.ShortInlineI:
                        if (offset < il.Length)
                        {
                            sb.Append((sbyte)il[offset]);
                            offset++;
                        }
                        break;

                    case OperandType.InlineI:
                        if (offset + 3 < il.Length)
                        {
                            sb.Append(BitConverter.ToInt32(il, offset));
                            offset += 4;
                        }
                        break;

                    case OperandType.InlineI8:
                        if (offset + 7 < il.Length)
                        {
                            sb.Append(BitConverter.ToInt64(il, offset));
                            offset += 8;
                        }
                        break;

                    case OperandType.ShortInlineR:
                        if (offset + 3 < il.Length)
                        {
                            sb.Append(BitConverter.ToSingle(il, offset));
                            offset += 4;
                        }
                        break;

                    case OperandType.InlineR:
                        if (offset + 7 < il.Length)
                        {
                            sb.Append(BitConverter.ToDouble(il, offset));
                            offset += 8;
                        }
                        break;

                    case OperandType.InlineString:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            try
                            {
                                string s = module.ResolveString(token);
                                sb.AppendFormat("\"{0}\"", EscapeString(s));
                            }
                            catch
                            {
                                sb.AppendFormat("token(0x{0:X8})", token);
                            }
                        }
                        break;

                    case OperandType.InlineMethod:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            try
                            {
                                MethodBase mb = module.ResolveMethod(token);
                                sb.AppendFormat("{0}::{1}",
                                    FormatType(mb.DeclaringType), mb.Name);
                            }
                            catch
                            {
                                sb.AppendFormat("method(0x{0:X8})", token);
                            }
                        }
                        break;

                    case OperandType.InlineField:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            try
                            {
                                FieldInfo fi = module.ResolveField(token);
                                sb.AppendFormat("{0}::{1}",
                                    FormatType(fi.DeclaringType), fi.Name);
                            }
                            catch
                            {
                                sb.AppendFormat("field(0x{0:X8})", token);
                            }
                        }
                        break;

                    case OperandType.InlineType:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            try
                            {
                                Type t = module.ResolveType(token);
                                sb.Append(FormatType(t));
                            }
                            catch
                            {
                                sb.AppendFormat("type(0x{0:X8})", token);
                            }
                        }
                        break;

                    case OperandType.InlineTok:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            try
                            {
                                MemberInfo mi = module.ResolveMember(token);
                                sb.Append(mi.Name);
                            }
                            catch
                            {
                                sb.AppendFormat("token(0x{0:X8})", token);
                            }
                        }
                        break;

                    case OperandType.InlineSig:
                        if (offset + 3 < il.Length)
                        {
                            int token = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            sb.AppendFormat("sig(0x{0:X8})", token);
                        }
                        break;

                    case OperandType.ShortInlineVar:
                        if (offset < il.Length)
                        {
                            sb.AppendFormat("V_{0}", il[offset]);
                            offset++;
                        }
                        break;

                    case OperandType.InlineVar:
                        if (offset + 1 < il.Length)
                        {
                            sb.AppendFormat("V_{0}", BitConverter.ToInt16(il, offset));
                            offset += 2;
                        }
                        break;

                    case OperandType.InlineSwitch:
                        if (offset + 3 < il.Length)
                        {
                            int count = BitConverter.ToInt32(il, offset);
                            offset += 4;
                            int baseOff = offset + count * 4;
                            sb.Append("(");
                            for (int i = 0; i < count && offset + 3 < il.Length; i++)
                            {
                                if (i > 0) sb.Append(", ");
                                int target = baseOff + BitConverter.ToInt32(il, offset);
                                sb.AppendFormat("IL_{0:X4}", target);
                                offset += 4;
                            }
                            sb.Append(")");
                        }
                        break;
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        public static string FormatType(Type type)
        {
            if (type == null) return "void";
            if (type == typeof(void)) return "void";
            if (type == typeof(int)) return "int32";
            if (type == typeof(long)) return "int64";
            if (type == typeof(short)) return "int16";
            if (type == typeof(byte)) return "uint8";
            if (type == typeof(sbyte)) return "int8";
            if (type == typeof(uint)) return "uint32";
            if (type == typeof(ulong)) return "uint64";
            if (type == typeof(ushort)) return "uint16";
            if (type == typeof(float)) return "float32";
            if (type == typeof(double)) return "float64";
            if (type == typeof(bool)) return "bool";
            if (type == typeof(char)) return "char";
            if (type == typeof(string)) return "string";
            if (type == typeof(object)) return "object";
            if (type == typeof(IntPtr)) return "native int";
            if (type == typeof(UIntPtr)) return "native uint";

            if (type.IsArray)
                return FormatType(type.GetElementType()) + "[]";

            if (type.IsByRef)
                return FormatType(type.GetElementType()) + "&";

            if (type.IsPointer)
                return FormatType(type.GetElementType()) + "*";

            if (type.IsGenericType)
            {
                string name = type.Name;
                int idx = name.IndexOf('`');
                if (idx > 0) name = name.Substring(0, idx);
                Type[] args = type.GetGenericArguments();
                StringBuilder sb = new StringBuilder();
                sb.Append(type.Namespace != null ? type.Namespace + "." + name : name);
                sb.Append("<");
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(FormatType(args[i]));
                }
                sb.Append(">");
                return sb.ToString();
            }

            return type.FullName ?? type.Name;
        }

        private static string EscapeString(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");
        }
    }
}
