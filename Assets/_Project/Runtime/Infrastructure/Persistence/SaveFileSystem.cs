using System;
using System.IO;
using System.Text;

namespace LifeSim.Infrastructure.Persistence
{
	public interface ISaveFileSystem
	{
		void EnsureDirectory(string path);

		bool Exists(string path);

		long Length(string path);

		string ReadAllText(string path, int maximumBytes);

		void WriteAllTextAndFlush(string path, string contents);

		void Move(string sourcePath, string destinationPath);

		void Replace(string sourcePath, string destinationPath, string backupPath);

		void Delete(string path);

		string[] DirectoryNames(string path);

		DateTime LastWriteUtc(string path);
	}

	public sealed class PhysicalSaveFileSystem : ISaveFileSystem
	{
		public void EnsureDirectory(string path)
		{
			Directory.CreateDirectory(path);
		}

		public bool Exists(string path)
		{
			return File.Exists(path);
		}

		public long Length(string path)
		{
			return new FileInfo(path).Length;
		}

		public string ReadAllText(string path, int maximumBytes)
		{
			using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				if (stream.Length > maximumBytes)
				{
					throw new InvalidDataException("Save file exceeds the configured size limit.");
				}

				using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
				{
					return reader.ReadToEnd();
				}
			}
		}

		public void WriteAllTextAndFlush(string path, string contents)
		{
			using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
			using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
			{
				writer.Write(contents);
				writer.Flush();
				stream.Flush();
			}
		}

		public void Move(string sourcePath, string destinationPath)
		{
			File.Move(sourcePath, destinationPath);
		}

		public void Replace(string sourcePath, string destinationPath, string backupPath)
		{
			File.Replace(sourcePath, destinationPath, backupPath);
		}

		public void Delete(string path)
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}

		public string[] DirectoryNames(string path)
		{
			if (!Directory.Exists(path))
			{
				return Array.Empty<string>();
			}

			string[] names = Directory.GetDirectories(path);

			for (int index = 0; index < names.Length; index++)
			{
				names[index] = Path.GetFileName(names[index]);
			}

			return names;
		}

		public DateTime LastWriteUtc(string path)
		{
			return File.GetLastWriteTimeUtc(path);
		}
	}
}