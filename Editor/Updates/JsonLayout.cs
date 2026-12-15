using System.Text;

namespace Elora.SDK.Editor.Updates
{
    public class JsonLayout
    {
        private const string Step = "  ";

        public string Indent(string json)
        {
            StringBuilder builder = new StringBuilder();
            int depth = 0;
            bool inText = false;

            for (int index = 0; index < json.Length; index++)
            {
                char character = json[index];

                if (inText)
                {
                    builder.Append(character);

                    if (character == '\\' && index + 1 < json.Length)
                    {
                        index++;
                        builder.Append(json[index]);
                    }
                    else if (character == '"')
                    {
                        inText = false;
                    }

                    continue;
                }

                switch (character)
                {
                    case '"':
                        inText = true;
                        builder.Append(character);
                        break;

                    case '{':
                    case '[':
                        builder.Append(character);

                        if (IsClosedNext(json, index))
                        {
                            index++;
                            builder.Append(json[index]);
                            break;
                        }

                        depth++;
                        NewLine(builder, depth);
                        break;

                    case '}':
                    case ']':
                        depth--;
                        NewLine(builder, depth);
                        builder.Append(character);
                        break;

                    case ',':
                        builder.Append(character);
                        NewLine(builder, depth);
                        break;

                    case ':':
                        builder.Append(": ");
                        break;

                    default:
                        if (char.IsWhiteSpace(character) == false)
                        {
                            builder.Append(character);
                        }

                        break;
                }
            }

            return builder.Append('\n').ToString();
        }

        private bool IsClosedNext(string json, int index)
        {
            return index + 1 < json.Length && (json[index + 1] == '}' || json[index + 1] == ']');
        }

        private void NewLine(StringBuilder builder, int depth)
        {
            builder.Append('\n');

            for (int level = 0; level < depth; level++)
            {
                builder.Append(Step);
            }
        }
    }
}
