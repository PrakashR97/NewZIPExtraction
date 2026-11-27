public void Main()
{
    bool fireAgain = false;

    string tempPath = "";
    string destinationPath = "";
    string backupPath = "";

    bool ownsTempFolder = false;
    bool backupCreated = false;

    try
    {
        // 1. Read SSIS variables
        string zipPath =
            Dts.Variables["User::ZipFilePath"]
               .Value.ToString();

        string destinationRoot =
            Dts.Variables["User::DestinationRoot"]
               .Value.ToString();

        string processingID =
            Dts.Variables["User::ProcessingID"]
               .Value.ToString();

        // 2. Validate ZIP file
        if (!System.IO.File.Exists(zipPath))
        {
            throw new System.IO.FileNotFoundException(
                "ZIP file not found: " + zipPath);
        }

        // 3. Validate extraction root
        if (!System.IO.Directory.Exists(destinationRoot))
        {
            throw new System.IO.DirectoryNotFoundException(
                "Extract folder not found: " +
                destinationRoot);
        }

        // 4. Validate Processing ID
        System.Guid parsedID;

        if (!System.Guid.TryParse(
            processingID, out parsedID))
        {
            throw new System.Exception(
                "Invalid ProcessingID: " + processingID);
        }

        // 5. Get ZIP folder name
        string folderName =
            System.IO.Path.GetFileNameWithoutExtension(
                zipPath);

        // Protect reserved folders
        if (string.IsNullOrWhiteSpace(folderName) ||
            folderName == "." ||
            folderName == ".." ||
            folderName.Equals(
                "Archive",
                System.StringComparison.OrdinalIgnoreCase))
        {
            throw new System.Exception(
                "Invalid extraction folder: " + folderName);
        }

        // 6. Prepare final destination
        destinationPath =
            System.IO.Path.Combine(
                destinationRoot,
                folderName);

        // 7. Generate short temporary folder name
        string shortID =
            parsedID.ToString("N").Substring(0, 8);

        tempPath =
            System.IO.Path.Combine(
                destinationRoot,
                "_T_" + shortID);

        backupPath =
            System.IO.Path.Combine(
                destinationRoot,
                "_B_" + shortID);

        // 8. Validate temporary and backup folders
        if (System.IO.Directory.Exists(tempPath) ||
            System.IO.Directory.Exists(backupPath))
        {
            throw new System.IO.IOException(
                "Temporary or backup folder already exists.");
        }

        // 9. Create temporary folder
        System.IO.Directory.CreateDirectory(tempPath);

        ownsTempFolder = true;

        // 10. Extract ZIP into temporary folder
        System.IO.Compression.ZipFile.ExtractToDirectory(
            zipPath,
            tempPath);

        // 11. Backup existing extraction folder
        if (System.IO.Directory.Exists(destinationPath))
        {
            MoveFolderWithRetry(
                destinationPath,
                backupPath);

            backupCreated = true;
        }

        // 12. Move new extraction to final destination
        MoveFolderWithRetry(
            tempPath,
            destinationPath);

        ownsTempFolder = false;

        // 13. Delete old backup after successful move
        if (backupCreated)
        {
            try
            {
                System.IO.Directory.Delete(
                    backupPath,
                    true);

                backupCreated = false;
            }
            catch (System.Exception cleanupEx)
            {
                Dts.Events.FireWarning(
                    0,
                    "ZIP Backup Cleanup",
                    cleanupEx.ToString(),
                    "",
                    0);
            }
        }

        // 14. Log success
        Dts.Events.FireInformation(
            0,
            "ZIP Extraction",
            "Successfully extracted: " + zipPath +
            " | Destination: " + destinationPath +
            " | ProcessingID: " + processingID,
            "",
            0,
            ref fireAgain);

        Dts.TaskResult =
            (int)ScriptResults.Success;
    }
    catch (System.Exception ex)
    {
        // 15. Restore old folder if replacement failed
        try
        {
            if (backupCreated &&
                System.IO.Directory.Exists(backupPath) &&
                !System.IO.Directory.Exists(destinationPath))
            {
                MoveFolderWithRetry(
                    backupPath,
                    destinationPath);
            }
        }
        catch (System.Exception restoreEx)
        {
            Dts.Events.FireWarning(
                0,
                "ZIP Backup Restore",
                restoreEx.ToString(),
                "",
                0);
        }

        // 16. Clean incomplete temporary folder
        try
        {
            if (ownsTempFolder &&
                System.IO.Directory.Exists(tempPath))
            {
                System.IO.Directory.Delete(
                    tempPath,
                    true);
            }
        }
        catch (System.Exception cleanupEx)
        {
            Dts.Events.FireWarning(
                0,
                "ZIP Extraction Cleanup",
                cleanupEx.ToString(),
                "",
                0);
        }

        // 17. Log failure
        Dts.Events.FireError(
            0,
            "ZIP Extraction",
            ex.ToString(),
            "",
            0);

        Dts.TaskResult =
            (int)ScriptResults.Failure;
    }
}


// Retry method for intermittent network folder locks
private void MoveFolderWithRetry(
    string sourcePath,
    string targetPath)
{
    int maxRetries = 3;

    for (int attempt = 1;
         attempt <= maxRetries;
         attempt++)
    {
        try
        {
            System.IO.Directory.Move(
                sourcePath,
                targetPath);

            return;
        }
        catch (System.IO.IOException)
        {
            if (attempt == maxRetries ||
                System.IO.Directory.Exists(targetPath))
            {
                throw;
            }
        }
        catch (System.UnauthorizedAccessException)
        {
            if (attempt == maxRetries ||
                System.IO.Directory.Exists(targetPath))
            {
                throw;
            }
        }

        Dts.Events.FireWarning(
            0,
            "Folder Move Retry",
            "Move failed. Retry attempt: " + attempt,
            "",
            0);

        System.Threading.Thread.Sleep(2000);
    }
}



public void Main()
{
    bool fireAgain = false;
    string tempPath = "";
    bool ownsTempFolder = false;

    try
    {
        // 1. Read SSIS variables
        string zipPath =
            Dts.Variables["User::ZipFilePath"]
               .Value.ToString();

        string destinationRoot =
            Dts.Variables["User::DestinationRoot"]
               .Value.ToString();

        string processingID =
            Dts.Variables["User::ProcessingID"]
               .Value.ToString();

        // 2. Validate ZIP file
        if (!System.IO.File.Exists(zipPath))
        {
            throw new System.IO.FileNotFoundException(
                "ZIP file not found: " + zipPath);
        }

        // 3. Validate existing extraction root
        if (!System.IO.Directory.Exists(destinationRoot))
        {
            throw new System.IO.DirectoryNotFoundException(
                "Extract folder not found: " +
                destinationRoot);
        }

        // 4. Validate Processing ID
        System.Guid parsedID;

        if (!System.Guid.TryParse(
            processingID, out parsedID))
        {
            throw new System.Exception(
                "Invalid ProcessingID: " + processingID);
        }

        // 5. Get ZIP folder name
        string folderName =
            System.IO.Path.GetFileNameWithoutExtension(
                zipPath);

        // 6. Prepare destination path
        // No month folder creation
        string destinationPath =
            System.IO.Path.Combine(
                destinationRoot,
                folderName);

        // 7. Check existing extraction folder
        if (System.IO.Directory.Exists(destinationPath))
        {
            throw new System.IO.IOException(
                "Extraction folder already exists: " +
                destinationPath);
        }

        // 8. Prepare temporary extraction folder
        tempPath =
            destinationPath + "_TEMP_" + processingID;

        if (System.IO.Directory.Exists(tempPath))
        {
            throw new System.IO.IOException(
                "Temporary folder already exists: " +
                tempPath);
        }

        System.IO.Directory.CreateDirectory(tempPath);
        ownsTempFolder = true;

        // 9. Extract ZIP into temporary folder
        System.IO.Compression.ZipFile.ExtractToDirectory(
            zipPath,
            tempPath);

        // 10. Move temporary folder to final destination
        int maxRetries = 3;

        for (int attempt = 1;
             attempt <= maxRetries;
             attempt++)
        {
            try
            {
                System.IO.Directory.Move(
                    tempPath,
                    destinationPath);

                ownsTempFolder = false;

                break;
            }
            catch (System.IO.IOException)
            {
                if (attempt == maxRetries ||
                    System.IO.Directory.Exists(destinationPath))
                {
                    throw;
                }

                Dts.Events.FireWarning(
                    0,
                    "ZIP Extraction Retry",
                    "Move failed. Retry attempt: " +
                    attempt,
                    "",
                    0);

                System.Threading.Thread.Sleep(2000);
            }
            catch (System.UnauthorizedAccessException)
            {
                if (attempt == maxRetries ||
                    System.IO.Directory.Exists(destinationPath))
                {
                    throw;
                }

                Dts.Events.FireWarning(
                    0,
                    "ZIP Extraction Retry",
                    "Access denied. Retry attempt: " +
                    attempt,
                    "",
                    0);

                System.Threading.Thread.Sleep(2000);
            }
        }

        // 11. Log extraction success
        Dts.Events.FireInformation(
            0,
            "ZIP Extraction",
            "Successfully extracted: " + zipPath +
            " | Destination: " + destinationPath +
            " | ProcessingID: " + processingID,
            "",
            0,
            ref fireAgain);

        Dts.TaskResult =
            (int)ScriptResults.Success;
    }
    catch (System.Exception ex)
    {
        // 12. Clean up incomplete temporary folder
        try
        {
            if (ownsTempFolder &&
                !string.IsNullOrEmpty(tempPath) &&
                System.IO.Directory.Exists(tempPath))
            {
                System.IO.Directory.Delete(
                    tempPath,
                    true);
            }
        }
        catch (System.Exception cleanupEx)
        {
            Dts.Events.FireWarning(
                0,
                "ZIP Extraction Cleanup",
                cleanupEx.ToString(),
                "",
                0);
        }

        // 13. Log extraction failure
        Dts.Events.FireError(
            0,
            "ZIP Extraction",
            ex.ToString(),
            "",
            0);

        Dts.TaskResult =
            (int)ScriptResults.Failure;
    }
}




public void Main()
{
    bool fireAgain = false;

    try
    {
        string zipPath =
            Dts.Variables["User::ZipFilePath"]
               .Value.ToString();

        string destinationRoot =
            Dts.Variables["User::DestinationRoot"]
               .Value.ToString();

        // Validate ZIP file
        System.IO.FileInfo file =
            new System.IO.FileInfo(zipPath);

        if (!file.Exists)
        {
            throw new System.IO.FileNotFoundException(
                "ZIP file not found", zipPath);
        }

        // Validate existing extraction folder
        if (!System.IO.Directory.Exists(destinationRoot))
        {
            throw new System.IO.DirectoryNotFoundException(
                "Extraction folder not found: " +
                destinationRoot);
        }

        // Keep original file metadata
        DateTime modifiedDate = file.LastWriteTime;

        // Processing month for logging only
        string monthFolder =
            DateTime.Now.ToString("yyyyMM");

        // Get ZIP folder name
        string zipFolderName =
            System.IO.Path.GetFileNameWithoutExtension(
                file.Name);

        // Direct extraction path without month folder
        string destinationPath =
            System.IO.Path.Combine(
                destinationRoot,
                zipFolderName);

        // Populate SSIS variables
        Dts.Variables["User::ZipFileName"].Value =
            file.Name;

        Dts.Variables["User::ModifiedDate"].Value =
            modifiedDate;

        Dts.Variables["User::FileSize"].Value =
            file.Length;

        Dts.Variables["User::ProcessingID"].Value =
            System.Guid.NewGuid().ToString();

        Dts.Variables["User::MonthFolder"].Value =
            monthFolder;

        Dts.Variables["User::DestinationPath"].Value =
            destinationPath;

        // Log information
        Dts.Events.FireInformation(
            0,
            "ZIP Extraction",
            "ZIP identified: " + file.Name +
            " | Modified Date: " + modifiedDate +
            " | Destination: " + destinationPath,
            "",
            0,
            ref fireAgain);

        Dts.TaskResult =
            (int)ScriptResults.Success;
    }
    catch (Exception ex)
    {
        Dts.Events.FireError(
            0,
            "ZIP Extraction",
            ex.ToString(),
            "",
            0);

        Dts.TaskResult =
            (int)ScriptResults.Failure;
    }
}



public void Main()
{
    bool fireAgain = false;

    try
    {
        string zipPath =
            Dts.Variables["User::ZipFilePath"].Value.ToString();

        string destinationRoot =
            Dts.Variables["User::DestinationRoot"].Value.ToString();

        System.IO.FileInfo file =
            new System.IO.FileInfo(zipPath);

        if (!file.Exists)
            throw new System.IO.FileNotFoundException(
                "ZIP file not found", zipPath);

        // Keep original file metadata for logging
        DateTime modifiedDate = file.LastWriteTime;

        // Always use CURRENT processing month
        DateTime today = DateTime.Now;

        string monthFolder = today.ToString("yyyyMM");

        string monthPath =
            System.IO.Path.Combine(
                destinationRoot, monthFolder);

        System.IO.Directory.CreateDirectory(monthPath);

        // One separate folder for each ZIP
        string zipFolderName =
            System.IO.Path.GetFileNameWithoutExtension(
                file.Name);

        string destinationPath =
            System.IO.Path.Combine(
                monthPath, zipFolderName);

        // Populate SSIS variables
        Dts.Variables["User::ZipFileName"].Value =
            file.Name;

        Dts.Variables["User::ModifiedDate"].Value =
            modifiedDate;

        Dts.Variables["User::FileSize"].Value =
            file.Length;

        Dts.Variables["User::ProcessingID"].Value =
            System.Guid.NewGuid().ToString();

        Dts.Variables["User::MonthFolder"].Value =
            monthFolder;

        Dts.Variables["User::DestinationPath"].Value =
            destinationPath;

        Dts.Events.FireInformation(
            0, "ZIP Extraction",
            "ZIP identified: " + file.Name +
            " | Modified Date: " + modifiedDate +
            " | Processing Month: " + monthFolder +
            " | Destination: " + destinationPath,
            "", 0, ref fireAgain);

        Dts.TaskResult = (int)ScriptResults.Success;
    }
    catch (Exception ex)
    {
        Dts.Events.FireError(
            0, "ZIP Extraction",
            ex.ToString(), "", 0);

        Dts.TaskResult = (int)ScriptResults.Failure;
    }
}

