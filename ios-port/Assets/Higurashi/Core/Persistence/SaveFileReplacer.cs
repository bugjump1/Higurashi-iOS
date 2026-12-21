using System;
using System.Collections.Generic;
using System.IO;

namespace Higurashi.IOS.Persistence
{
    /// <summary>
    /// Minimal file-system surface used by <see cref="SaveFileReplacer"/> so the
    /// replacement protocol can be fault-injected in tests. Only operations that
    /// exist on every Unity 6000 / .NET Standard 2.1 / iOS IL2CPP target are
    /// required (no <c>File.Replace</c>, no overwriting <c>File.Move</c>).
    /// </summary>
    public interface ISaveFileOperations
    {
        bool Exists(string path);

        void Delete(string path);

        void Move(string source, string destination);
    }

    public sealed class SystemSaveFileOperations : ISaveFileOperations
    {
        public static readonly SystemSaveFileOperations Instance = new SystemSaveFileOperations();

        public bool Exists(string path)
        {
            return File.Exists(path);
        }

        public void Delete(string path)
        {
            File.Delete(path);
        }

        public void Move(string source, string destination)
        {
            File.Move(source, destination);
        }
    }

    public enum SaveCommitOutcome
    {
        CreatedNew,
        ReplacedExisting
    }

    public readonly struct SaveRecoveryResult
    {
        public SaveRecoveryResult(bool restoredBackup, bool removedTemporary)
        {
            RestoredBackup = restoredBackup;
            RemovedTemporary = removedTemporary;
        }

        public bool RestoredBackup { get; }

        public bool RemovedTemporary { get; }
    }

    /// <summary>
    /// Crash-safe save replacement built only from rename (move) operations.
    ///
    /// Protocol for an existing target:
    ///   1. the caller has already written and flushed <c>target.tmp</c>;
    ///   2. delete any stale <c>target.bak</c>;
    ///   3. move <c>target</c> to <c>target.bak</c>;
    ///   4. move <c>target.tmp</c> to <c>target</c>;
    ///   5. delete <c>target.bak</c> (best effort).
    /// A failure in step 4 restores the backup before the exception escapes. A
    /// process interruption between steps 3 and 4 leaves <c>target.bak</c>
    /// beside a missing target, which <see cref="RecoverInterrupted"/> restores
    /// on the next launch. The previous valid save is therefore always either
    /// the live target or the backup, never lost.
    /// </summary>
    public static class SaveFileReplacer
    {
        public const string BackupSuffix = ".bak";
        public const string TemporarySuffix = ".tmp";

        public static string BackupPathFor(string targetPath)
        {
            return targetPath + BackupSuffix;
        }

        public static string TemporaryPathFor(string targetPath)
        {
            return targetPath + TemporarySuffix;
        }

        public static SaveCommitOutcome Commit(
            string temporaryPath,
            string targetPath,
            ISaveFileOperations files = null)
        {
            if (string.IsNullOrEmpty(temporaryPath))
            {
                throw new ArgumentException("A temporary path is required.", nameof(temporaryPath));
            }
            if (string.IsNullOrEmpty(targetPath))
            {
                throw new ArgumentException("A target path is required.", nameof(targetPath));
            }

            files = files ?? SystemSaveFileOperations.Instance;
            if (!files.Exists(temporaryPath))
            {
                throw new FileNotFoundException(
                    "The temporary save file does not exist.", temporaryPath);
            }

            var backupPath = BackupPathFor(targetPath);
            if (!files.Exists(targetPath))
            {
                // First save, or a leftover backup from an interrupted swap that
                // was never recovered. A rename is atomic, so the target either
                // appears complete or not at all.
                var hadBackup = files.Exists(backupPath);
                try
                {
                    files.Move(temporaryPath, targetPath);
                }
                catch
                {
                    if (hadBackup && !files.Exists(targetPath))
                    {
                        TryMove(files, backupPath, targetPath);
                    }
                    throw;
                }

                if (hadBackup)
                {
                    TryDelete(files, backupPath);
                }
                return SaveCommitOutcome.CreatedNew;
            }

            if (files.Exists(backupPath))
            {
                files.Delete(backupPath);
                if (files.Exists(backupPath))
                {
                    throw new IOException("Unable to clear the stale save backup: " + backupPath);
                }
            }

            // The target is untouched if this move throws.
            files.Move(targetPath, backupPath);
            try
            {
                files.Move(temporaryPath, targetPath);
            }
            catch
            {
                if (!files.Exists(targetPath))
                {
                    // If even the rollback fails, RecoverInterrupted restores the
                    // backup on the next launch.
                    TryMove(files, backupPath, targetPath);
                }
                throw;
            }

            TryDelete(files, backupPath);
            return SaveCommitOutcome.ReplacedExisting;
        }

        /// <summary>
        /// Repairs the leftovers of an interrupted commit. Call before writing a
        /// new temporary file (typically once per slot at startup).
        /// </summary>
        public static SaveRecoveryResult RecoverInterrupted(
            string targetPath,
            ISaveFileOperations files = null)
        {
            files = files ?? SystemSaveFileOperations.Instance;
            var backupPath = BackupPathFor(targetPath);
            var temporaryPath = TemporaryPathFor(targetPath);
            var restored = false;
            var removedTemporary = false;

            if (!files.Exists(targetPath) && files.Exists(backupPath))
            {
                // The swap window was interrupted: the backup is the last save
                // that was known to be complete.
                files.Move(backupPath, targetPath);
                restored = true;
            }

            if (files.Exists(temporaryPath))
            {
                // A temporary file is either a partial write or the unpromoted
                // newer copy; neither is a validated save.
                removedTemporary = TryDelete(files, temporaryPath);
            }

            return new SaveRecoveryResult(restored, removedTemporary);
        }

        /// <summary>
        /// Explicitly deletes a save slot together with its exact backup and
        /// temporary sidecars (<c>.hgs.bak</c>, <c>.hgs.tmp</c>). Sidecars are
        /// removed first so a failed backup cleanup aborts BEFORE touching the
        /// live save file, ensuring an old backup can never resurrect after a
        /// restart while leaving unrelated slots and archive backups untouched.
        /// </summary>
        public static void DeleteSlot(string targetPath, ISaveFileOperations files = null)
        {
            if (string.IsNullOrEmpty(targetPath))
            {
                throw new ArgumentException("A target path is required.", nameof(targetPath));
            }

            files = files ?? SystemSaveFileOperations.Instance;
            var backupPath = BackupPathFor(targetPath);
            var temporaryPath = TemporaryPathFor(targetPath);

            if (files.Exists(backupPath))
            {
                files.Delete(backupPath);
                if (files.Exists(backupPath))
                {
                    throw new IOException("Unable to delete save backup: " + backupPath);
                }
            }

            if (files.Exists(temporaryPath))
            {
                files.Delete(temporaryPath);
                if (files.Exists(temporaryPath))
                {
                    throw new IOException("Unable to delete temporary save: " + temporaryPath);
                }
            }

            if (files.Exists(targetPath))
            {
                files.Delete(targetPath);
                if (files.Exists(targetPath))
                {
                    throw new IOException("Unable to delete save file: " + targetPath);
                }
            }
        }

        /// <summary>
        /// Extracts deduplicated exact <c>slot-*.hgs</c> target paths from a
        /// directory listing that have a <c>.hgs.bak</c> or <c>.hgs.tmp</c>
        /// sidecar, deliberately ignoring diagnostic backups such as
        /// <c>slot-1.hgs.invalid-*.bak</c>.
        /// </summary>
        public static List<string> ExtractRecoverableTargets(IEnumerable<string> filePaths)
        {
            var targets = new List<string>();
            if (filePaths == null)
            {
                return targets;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var filePath in filePaths)
            {
                if (string.IsNullOrEmpty(filePath))
                {
                    continue;
                }

                string target = null;
                if (filePath.EndsWith(".hgs" + BackupSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    target = filePath.Substring(0, filePath.Length - BackupSuffix.Length);
                }
                else if (filePath.EndsWith(".hgs" + TemporarySuffix, StringComparison.OrdinalIgnoreCase))
                {
                    target = filePath.Substring(0, filePath.Length - TemporarySuffix.Length);
                }

                if (target == null)
                {
                    continue;
                }

                var fileName = Path.GetFileName(target);
                if (string.IsNullOrEmpty(fileName) ||
                    !fileName.StartsWith("slot-", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (seen.Add(target))
                {
                    targets.Add(target);
                }
            }

            return targets;
        }

        /// <summary>
        /// Recovers each candidate target slot with per-slot exception isolation
        /// so a failure on one slot never blocks recovery of the remaining slots.
        /// </summary>
        public static void RecoverInterruptedSlots(
            IEnumerable<string> targetPaths,
            ISaveFileOperations files = null,
            Action<string, SaveRecoveryResult> onRecovered = null,
            Action<string, Exception> onError = null)
        {
            if (targetPaths == null)
            {
                return;
            }

            files = files ?? SystemSaveFileOperations.Instance;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var target in targetPaths)
            {
                if (string.IsNullOrEmpty(target) || !seen.Add(target))
                {
                    continue;
                }

                try
                {
                    var result = RecoverInterrupted(target, files);
                    onRecovered?.Invoke(target, result);
                }
                catch (Exception exception)
                {
                    onError?.Invoke(target, exception);
                }
            }
        }

        private static bool TryDelete(ISaveFileOperations files, string path)
        {
            try
            {
                files.Delete(path);
                return !files.Exists(path);
            }
            catch
            {
                return false;
            }
        }

        private static void TryMove(ISaveFileOperations files, string source, string destination)
        {
            try
            {
                files.Move(source, destination);
            }
            catch
            {
                // Leave the recoverable backup in place.
            }
        }
    }
}
