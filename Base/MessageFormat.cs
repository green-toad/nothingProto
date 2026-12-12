using System;
using AVcontrol;


namespace Nothing.Message
{
    public class Box(byte[] content, Box.Type type)
    {
        public readonly byte[] content = content;
        public readonly Type type = type;

        public enum Type : byte
        {
            Meat = 0,
            FirstConfigurationKey = 2,
            SecondConfigurationKey = 3,
            Disconnect= 4,
            Target = 1,
        }

        public static byte[] Pack(Box cat)
        {
            ArgumentNullException.ThrowIfNull(cat);

            int contentLength = cat.content.Length;
            byte[] result = new byte[1 + 4 + contentLength];

            result[0] = (byte)cat.type;
            ToBinary.LittleEndian<Int32>(contentLength).CopyTo(result, 1);

            if (contentLength > 0)
                Array.Copy(cat.content, 0, result, 5, contentLength);

            return result;
        }
        public static Box Unpack(byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);

            if (data.Length < 5)
                throw new ArgumentException("Data too short, minimum 5 bytes required.", nameof(data));

            Type type = (Type)data[0];
            int contentLength = FromBinary.LittleEndian<Int32>(data.AsSpan(1, 4));

            if (data.Length < 5 + contentLength)
                throw new ArgumentException($"Data length {data.Length} is less than expected {5 + contentLength}.", nameof(data));

            byte[] content = new byte[contentLength];
            if (contentLength > 0)
                Array.Copy(data, 5, content, 0, contentLength);

            return new Box(content, type);
        }
    }
}
