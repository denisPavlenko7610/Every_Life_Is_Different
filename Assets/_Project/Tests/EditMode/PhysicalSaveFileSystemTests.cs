using System;
using System.IO;
using LifeSim.Infrastructure.Persistence;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class PhysicalSaveFileSystemTests
	{
		[Test]
		public void ReadAllTextReturnsSmallFileAndRejectsFilesOverByteLimit()
		{
			PhysicalSaveFileSystem fileSystem = new PhysicalSaveFileSystem();
			string directory = Path.Combine(Path.GetTempPath(), "LifeSimPhysicalSaveTests", Guid.NewGuid().ToString("N"));
			string path = Path.Combine(directory, "save.json");

			try
			{
				fileSystem.EnsureDirectory(directory);
				fileSystem.WriteAllTextAndFlush(path, "save");

				Assert.That(fileSystem.ReadAllText(path, 4), Is.EqualTo("save"));
				Assert.Throws<InvalidDataException>(() => fileSystem.ReadAllText(path, 3));
			}
			finally
			{
				if (Directory.Exists(directory))
				{
					Directory.Delete(directory, true);
				}
			}
		}
	}
}