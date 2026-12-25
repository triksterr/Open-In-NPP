using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.ComponentModel.Design;
using System.IO;
using Task = System.Threading.Tasks.Task;

namespace OpenInNPP
{
	/// <summary>
	/// Команда открытия выбранного в Обозревателе решений файла в Notepad++.
	/// </summary>
	internal sealed class OpenInNppCommand
	{
		/// <summary>
		/// Идентификатор набора команд (совпадает с guidOpenInNPPPackageCmdSet в .vsct).
		/// </summary>
		public static readonly Guid CommandSet = new Guid("60fb71e1-a87a-4ddc-9a7a-507ae6d4b32e");

		/// <summary>
		/// Числовой идентификатор команды (совпадает с OpenInNppCommandId в .vsct).
		/// </summary>
		public const int CommandId = 0x0100;

		private readonly AsyncPackage package;

		private OpenInNppCommand(AsyncPackage package, OleMenuCommandService commandService)
		{
			this.package = package ?? throw new ArgumentNullException(nameof(package));
			commandService = commandService ?? throw new ArgumentNullException(nameof(commandService));

			var menuCommandID = new CommandID(CommandSet, CommandId);
			var menuItem = new OleMenuCommand(this.Execute, menuCommandID);
			menuItem.BeforeQueryStatus += this.OnBeforeQueryStatus;
			commandService.AddCommand(menuItem);
		}

		public static OpenInNppCommand Instance { get; private set; }

		public static async Task InitializeAsync(AsyncPackage package)
		{
			await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

			if (await package.GetServiceAsync(typeof(IMenuCommandService)) is OleMenuCommandService commandService)
			{
				Instance = new OpenInNppCommand(package, commandService);
			}
		}

		private static DTE2 GetDte()
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			// Важно: полное имя, потому что в классе есть поле package.
			return Microsoft.VisualStudio.Shell.Package.GetGlobalService(typeof(DTE)) as DTE2;
		}

		private void OnBeforeQueryStatus(object sender, EventArgs e)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			if (sender is OleMenuCommand menuCommand)
			{
				menuCommand.Enabled = HasSelectedFile();
				menuCommand.Visible = true;
			}
		}

		private bool HasSelectedFile()
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			DTE2 dte = GetDte();
			if (dte?.ToolWindows?.SolutionExplorer?.SelectedItems is Array selectedItems)
			{
				foreach (UIHierarchyItem item in selectedItems)
				{
					if (item.Object is ProjectItem projectItem && projectItem.FileCount > 0)
					{
						string filePath = TryGetFilePath(projectItem);
						if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
						{
							return true;
						}
					}
				}
			}

			return false;
		}

		private void Execute(object sender, EventArgs e)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			DTE2 dte = GetDte();
			if (dte == null)
			{
				return;
			}

			Array selectedItems = dte.ToolWindows.SolutionExplorer.SelectedItems as Array;
			if (selectedItems == null)
			{
				return;
			}

			string notepadPath = ResolveNotepadPlusPlusPath();
			if (string.IsNullOrEmpty(notepadPath))
			{
				VsShellUtilities.ShowMessageBox(
					this.package,
					"Не удалось найти notepad++.exe. Убедитесь, что Notepad++ установлен в стандартную папку или добавлен в PATH.",
					"OpenInNPP",
					OLEMSGICON.OLEMSGICON_WARNING,
					OLEMSGBUTTON.OLEMSGBUTTON_OK,
					OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
				return;
			}

			foreach (UIHierarchyItem item in selectedItems)
			{
				if (item.Object is ProjectItem projectItem && projectItem.FileCount > 0)
				{
					string filePath = TryGetFilePath(projectItem);
					if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
					{
						try
						{
							var startInfo = new System.Diagnostics.ProcessStartInfo
							{
								FileName = notepadPath,
								Arguments = $"\"{filePath}\"",
								UseShellExecute = true
							};

							System.Diagnostics.Process.Start(startInfo);
						}
						catch (Exception ex)
						{
							VsShellUtilities.ShowMessageBox(
								this.package,
								$"Не удалось запустить Notepad++: {ex.Message}",
								"OpenInNPP",
								OLEMSGICON.OLEMSGICON_WARNING,
								OLEMSGBUTTON.OLEMSGBUTTON_OK,
								OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
						}
					}
				}
			}
		}

		private static string TryGetFilePath(ProjectItem projectItem)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			try
			{
				// FileNames — коллекция с 1-базовой индексацией.
				return projectItem.FileNames[1] as string;
			}
			catch
			{
				return null;
			}
		}

		private static string ResolveNotepadPlusPlusPath()
		{
			string[] candidates =
			{
				@"C:\Program Files\Notepad++\notepad++.exe",
				@"C:\Program Files (x86)\Notepad++\notepad++.exe"
			};

			foreach (string candidate in candidates)
			{
				if (File.Exists(candidate))
				{
					return candidate;
				}
			}

			string pathEnv = Environment.GetEnvironmentVariable("PATH");
			if (!string.IsNullOrEmpty(pathEnv))
			{
				foreach (string dir in pathEnv.Split(Path.PathSeparator))
				{
					try
					{
						string fullPath = Path.Combine(dir.Trim(), "notepad++.exe");
						if (File.Exists(fullPath))
						{
							return fullPath;
						}
					}
					catch
					{
						// Игнорируем некорректные записи в PATH.
					}
				}
			}

			return null;
		}
	}
}