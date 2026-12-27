using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Task = System.Threading.Tasks.Task;

namespace OpenInNPP
{
	/// <summary>
	/// Команда открытия выбранного в Обозревателе решений файла в Notepad++.
	/// Поддерживает обычные проекты (.sln) и проекты, открытые как папка (Open Folder / CMake).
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

		private const uint VsshItemIdNil = 0xFFFFFFFF;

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
				bool hasSelectedFile = GetSelectedFilePaths().Count > 0;
				menuCommand.Visible = hasSelectedFile;
				menuCommand.Enabled = hasSelectedFile;
			}
		}

		private void Execute(object sender, EventArgs e)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			List<string> filePaths = GetSelectedFilePaths();
			if (filePaths.Count == 0)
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

			foreach (string filePath in filePaths)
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
					break;
				}
			}
		}

		/// <summary>
		/// Возвращает полные пути выбранных в Обозревателе решений файлов.
		/// </summary>
		private static List<string> GetSelectedFilePaths()
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			var paths = new List<string>();
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			// 1. Текущее выделение оболочки: работает и в обычном Solution Explorer,
			//    и в Open Folder / CMake (Workspace Explorer).
			AddPathsFromShellSelection(paths, seen);

			// 2. Резервный путь через DTE: ProjectItem в обычных проектах,
			//    а также объекты с publicly доступным свойством FullPath.
			AddPathsFromDteSelection(paths, seen);

			return paths;
		}

		private static void AddPathsFromShellSelection(List<string> paths, HashSet<string> seen)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			IVsMonitorSelection monitorSelection =
				Microsoft.VisualStudio.Shell.Package.GetGlobalService(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
			if (monitorSelection == null)
			{
				return;
			}

			IntPtr ppHier = IntPtr.Zero;
			IntPtr ppSC = IntPtr.Zero;
			try
			{
				int hr = monitorSelection.GetCurrentSelection(out ppHier, out uint itemId, out IVsMultiItemSelect multiSelect, out ppSC);
				if (hr != 0)
				{
					return;
				}

				if (multiSelect != null)
				{
					int selectionHr = multiSelect.GetSelectionInfo(out uint itemCount, out int singleHierarchy);
					if (selectionHr == 0 && itemCount > 0)
					{
						var items = new VSITEMSELECTION[itemCount];
						selectionHr = multiSelect.GetSelectedItems(0, itemCount, items);
						if (selectionHr == 0)
						{
							IVsHierarchy fallbackHierarchy = null;
							if (ppHier != IntPtr.Zero)
							{
								fallbackHierarchy = Marshal.GetObjectForIUnknown(ppHier) as IVsHierarchy;
							}

							for (int i = 0; i < items.Length; i++)
							{
								IVsHierarchy hierarchy = items[i].pHier ?? fallbackHierarchy;
								AddCanonicalPath(hierarchy, items[i].itemid, paths, seen);
							}
						}
					}

					return;
				}

				if (ppHier != IntPtr.Zero && itemId != VsshItemIdNil)
				{
					IVsHierarchy hierarchy = Marshal.GetObjectForIUnknown(ppHier) as IVsHierarchy;
					AddCanonicalPath(hierarchy, itemId, paths, seen);
				}
			}
			catch
			{
				// Ошибки модели выделения не должны ломать открытие меню;
				// остаётся резервный путь через DTE.
			}
			finally
			{
				if (ppSC != IntPtr.Zero)
				{
					Marshal.Release(ppSC);
				}
				if (ppHier != IntPtr.Zero)
				{
					Marshal.Release(ppHier);
				}
			}
		}

		private static void AddCanonicalPath(IVsHierarchy hierarchy, uint itemId, List<string> paths, HashSet<string> seen)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			if (hierarchy == null)
			{
				return;
			}

			try
			{
				int hr = hierarchy.GetCanonicalName(itemId, out string filePath);
				if (hr == 0 && IsExistingFile(filePath))
				{
					AddIfNew(filePath, paths, seen);
				}
			}
			catch
			{
				// Иерархия может не поддерживать канонические имена.
			}
		}

		private static void AddPathsFromDteSelection(List<string> paths, HashSet<string> seen)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			DTE2 dte = GetDte();
			if (dte == null)
			{
				return;
			}

			Array selectedItems;
			try
			{
				selectedItems = dte.ToolWindows?.SolutionExplorer?.SelectedItems as Array;
			}
			catch
			{
				return;
			}

			if (selectedItems == null)
			{
				return;
			}

			foreach (UIHierarchyItem item in selectedItems)
			{
				string filePath = TryGetFilePath(item);
				if (IsExistingFile(filePath))
				{
					AddIfNew(filePath, paths, seen);
				}
			}
		}

		private static string TryGetFilePath(UIHierarchyItem item)
		{
			ThreadHelper.ThrowIfNotOnUIThread();

			if (item == null)
			{
				return null;
			}

			object obj = null;
			try
			{
				obj = item.Object;
			}
			catch
			{
				return null;
			}

			if (obj is ProjectItem projectItem)
			{
				return TryGetFilePath(projectItem);
			}

			if (obj == null)
			{
				return null;
			}

			// В Open Folder / CMake DTE может возвращать узел рабочей области
			// (FileNode/IFileSystemNode) с открытым свойством FullPath.
			try
			{
				PropertyInfo fullPathProperty = obj.GetType().GetProperty("FullPath", BindingFlags.Public | BindingFlags.Instance);
				if (fullPathProperty != null && fullPathProperty.PropertyType == typeof(string) && fullPathProperty.CanRead)
				{
					return fullPathProperty.GetValue(obj, null) as string;
				}
			}
			catch
			{
				// Игнорируем недоступные свойства.
			}

			return null;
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

		private static bool IsExistingFile(string filePath)
		{
			return !string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath);
		}

		private static void AddIfNew(string filePath, List<string> paths, HashSet<string> seen)
		{
			string fullPath;
			try
			{
				fullPath = Path.GetFullPath(filePath);
			}
			catch
			{
				fullPath = filePath;
			}

			if (seen.Add(fullPath))
			{
				paths.Add(fullPath);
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
