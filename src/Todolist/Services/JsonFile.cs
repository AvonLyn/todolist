using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace Todolist.Services
{
    /// <summary>基于内置 DataContractJsonSerializer 的 JSON 文件读写（免第三方依赖，exe 单文件发布）。
    /// 日期使用 ISO 8601，数据文件人类可读、可手工编辑。</summary>
    public static class JsonFile
    {
        private static readonly DataContractJsonSerializerSettings IsoSettings =
            new DataContractJsonSerializerSettings
            {
                DateTimeFormat = new System.Runtime.Serialization.DateTimeFormat("yyyy-MM-dd'T'HH:mm:ss")
            };

        public static T Read<T>(string path) where T : class
        {
            var serializer = new DataContractJsonSerializer(typeof(T), IsoSettings);
            using (var fs = File.OpenRead(path))
                return serializer.ReadObject(fs) as T;
        }

        /// <summary>先写临时文件再替换，避免进程被杀时写坏数据文件。</summary>
        public static void WriteAtomic<T>(string path, T obj)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            var serializer = new DataContractJsonSerializer(typeof(T), IsoSettings);
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(fs, Encoding.UTF8, true, indent: true))
            {
                serializer.WriteObject(writer, obj);
                writer.Flush();
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
    }
}
