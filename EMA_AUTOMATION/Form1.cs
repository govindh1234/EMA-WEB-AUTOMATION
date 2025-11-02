
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Playwright;

namespace EMA_AUTOMATION
{
    public partial class Form1 : Form
    {
        private StringBuilder AllNodesStatus = new StringBuilder();
        public string FilePath, OutputPath;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnUploadFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Filter = "Excel files (*.xlsx;*.csv)|*.xlsv;*csv";
            if (op.ShowDialog() == DialogResult.OK)
            {
                FilePath = op.FileName;
                txtMrNumber.Text = FilePath;
            }
        }

        private void btnOutputPath_Click(object sender, EventArgs e)
        {
           OpenFileDialog op = new OpenFileDialog();
           op.Filter = "Text files (*.txt)|*.txt";
            if (op.ShowDialog() == DialogResult.OK)
            {
                OutputPath = op.FileName;
                txtOutputPath.Text = FilePath;
            }
        }
        private async void btnRun_Click(object sender, EventArgs e)
        {
            SetUiEnabled(false);
            try
            {
                string ema_Link = txtEmaUrl.Text.Trim();
                string emailId = txtEmailId.Text.Trim();
                var mrData = File.ReadAllLines(FilePath)
                             .Skip(1)
                             .Where(line => !string.IsNullOrWhiteSpace(line))
                             .Select(line => line.Split(','))
                             .Where(parts => parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
                             .Select(parts => new { MR = parts[0].Trim(), Key = parts[1].Trim() })
                             .ToList();
                DeleteFilesInHolder(FilePath);
                var tasks = new List<Task>();
                int port = 9333;
                object portLock = new object();
                SemaphoreSlim semaphore = new SemaphoreSlim(5);                            
                foreach (var item in mrData)
                {                   
                    tasks.Add(Task.Run(async () =>
                    {
                        await semaphore.WaitAsync();
                        int currentPort;
                        string profileDir;
                        lock (portLock) 
                        {
                            currentPort = port++;
                            profileDir = $"C:\\EdgeProfiles\\EdgeProfile_{item.MR}";
                        }
                        try
                        {
                            LaunchEdge(currentPort, profileDir);
                            await WaitForEdgeReadyAsync(currentPort);
                            var (playwright, browser, context, page) = await ConnectPlaywrightAsync(currentPort); 
                            if (!await NavigateAndSearchAsync(page, ema_Link, item.MR, emailId)) { await CloseBrowserAsync(browser,playwright,currentPort); return; }
                            if (!await UploadSiteDataAsync(page,item.MR, "Upload Site Data")) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await PerformMigrationOnCloudAsync(page, item.MR, "Perform Migration On Cloud")) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await StartDecryptionAsync(page, item.MR, item.Key)) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await MonitorPreMigrationAsync(page,item.MR)) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await MonitorUnpackDataAsync(page,item.MR)) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await FetchCulterDetailes(page,item.MR)) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await MoniterESISGeneration(page,item.MR)) { await CloseBrowserAsync(browser, playwright, currentPort); return; }
                            if (!await AllNodesStatusAsyn(page, item.MR))
                            {
                                await CloseBrowserAsync(browser, playwright, currentPort);
                                lblstatus.Text = AllNodesStatus + "MR Migration automation Completed Successfully!";
                                return; 
                            }
                            await browser.CloseAsync();
                            playwright.Dispose();
                        }
                        catch (Exception ex)
                        {
                            this.Invoke(new Action(() => lblstatus.Text = $"Error in MR {item.MR} : {ex.Message}"));
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }));
                }

                await Task.WhenAll(tasks);
                lblstatus.Text = "All MR processes completed successfully!";
            }
            catch (Exception ex)
            {
                lblstatus.Text = "Error: " + ex.Message;
            }
            finally
            {
                SetUiEnabled(true);
            }
        }
        private async Task WaitForEdgeReadyAsync(int portNumber)
        {
            using var client = new HttpClient();
            var url = $"http://localhost:{portNumber}/json/version";
            var timeout = DateTime.Now.AddSeconds(20);
            while (DateTime.Now < timeout)
            {
                try
                {
                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        // Edge CDP endpoint is ready!
                        await Task.Delay(1000); // short buffer time
                        return;
                    }
                }
                catch
                {
                    
                }
                await Task.Delay(1000);
            }

            throw new Exception($"Edge instance on port {portNumber} did not become ready within timeout.");
        }
        private void LaunchEdge(int PortNumber, string ProfileDir)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                Arguments = $"--remote-debugging-port={PortNumber} --remote-allow-origins=* --user-data-dir={ProfileDir}",
                UseShellExecute = true
            });
        }

        private async Task<(IPlaywright playwright, IBrowser browser, IBrowserContext context, IPage page)> ConnectPlaywrightAsync(int PortNumber)
        {
            try
            {
                var playwright = await Playwright.CreateAsync();
                var browser = await playwright.Chromium.ConnectOverCDPAsync($"http://localhost:{PortNumber}");
                var context = browser.Contexts.FirstOrDefault() ?? await browser.NewContextAsync();
                var page = context.Pages.FirstOrDefault() ?? await context.NewPageAsync();
                return (playwright, browser, context, page);
            }
            catch (Exception ex)
            {
                lblstatus.Text = ex.Message;
                throw;
            }
        }

        private async Task<bool> NavigateAndSearchAsync(IPage page, string portalLink, string mrNumber, string emailId)
        {
            try
            {
                await page.GotoAsync(portalLink);
                await Task.Delay(1000);
                var lableLocator = page.Locator("label.inputLabel", new PageLocatorOptions { HasTextString = "Username / Email"});
                bool isLabelVisible = await lableLocator.IsVisibleAsync();
                if (isLabelVisible)
                {
                    await page.FillAsync("#identifierInput", emailId);
                    await page.ClickAsync("#postButton");
                    await Task.Delay(2000);
                    await page.GetByRole(AriaRole.Link, new() { Name = "MY TASKS" }).ClickAsync();
                    await Task.Delay(2000);
                    await page.ClickAsync("button[title='Reset']");
                    await Task.Delay(2000);
                    await page.FillAsync("#txtSearch", mrNumber);
                    await Task.Delay(2000);
                    await page.ClickAsync("button[title='Search']");
                    await Task.Delay(2000);
                    await page.EvaluateAsync("window.scrollBy(0,400);");
                    await Task.Delay(2000);
                    await UpdateStatus(mrNumber, "Searching for MR Status : ", " MR searched successfully", OutputPath, page);
                    return true;
                }
                else
                {
                    await Task.Delay(2000);
                    await page.GetByRole(AriaRole.Link, new() { Name = "MY TASKS" }).ClickAsync();
                    await Task.Delay(2000);
                    await page.ClickAsync("button[title='Reset']");
                    await Task.Delay(2000);
                    await page.FillAsync("#txtSearch", mrNumber);
                    await Task.Delay(2000);
                    await page.ClickAsync("button[title='Search']");
                    await Task.Delay(2000);
                    await page.EvaluateAsync("window.scrollBy(0,400);");
                    await Task.Delay(2000);
                    await UpdateStatus(mrNumber, "Searching for MR Status : ", " MR searched successfully", OutputPath, page);
                    return true;
                }
                
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber,"Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> UploadSiteDataAsync(IPage page, string mrNumber, string taskToFind)
        {
            try
            {
                var result = await HandleTaskAsync(page, mrNumber, taskToFind);
                if (result)
                {
                    await page.EvaluateAsync("window.scrollBy(0,1200);");
                    await page.ClickAsync("text=Upload Site Data");
                    await UpdateStatus(mrNumber, "Upload Site Data button status :", "Clicked", OutputPath, page);
                    await Task.Delay(1000);
                    await page.Locator("button#btnActionComplete[page='_DownloadDCTool']").WaitForAsync(new() { State = WaitForSelectorState.Visible});
                    await OverrideConfirmAsync(page);
                    await page.ClickAsync("button#btnActionComplete[page='_DownloadDCTool']");
                    await UpdateStatus(mrNumber,"Action Complete Button status : ", "Clicked", OutputPath, page);
                    await Task.Delay(2000);
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch(Exception ex)
            {
                await UpdateStatus(mrNumber,"Exception : ",ex.Message,OutputPath, page);
                return false;
            }
        }

        private async Task<bool> PerformMigrationOnCloudAsync(IPage page, string mrNumber, string taskToFind)
        {
            try
            {
                await Task.Delay(15000);
                await page.EvaluateAsync("window.scrollBy(0,800);");
                var result = await HandleTaskAsync(page,mrNumber,taskToFind);
                if (result)
                {
                    var button = await page.QuerySelectorAsync("#btnReadyToStartStatus");
                    if (button != null && await button.IsVisibleAsync())
                    {
                        var timeout = DateTime.Now.AddMinutes(3);
                        while (DateTime.Now < timeout)
                        {
                            await OverrideConfirmAsync(page);
                            await button.ClickAsync();
                            await Task.Delay(30000);
                            if (await ValidateStatusAsync(page, mrNumber, "#spnReadyToStart", "SUCCESS"))
                            {
                                await UpdateStatus(mrNumber, "Task is ReadyToStart step status : ", "Task is ReadyToStart", OutputPath, page);
                                return true;
                            }
                            await UpdateStatus(mrNumber, "Task is ReadyToStart step status : ", "In-Progress", OutputPath, page);
                        }
                    }
                    else if (await ValidateStatusAsync(page, mrNumber, "#spnReadyToStart", "SUCCESS"))
                    {
                        await UpdateStatus(mrNumber, "Task is ReadyToStart step status : ", "Task is ReadyToStart", OutputPath, page);
                        return true;
                    }
                    await UpdateStatus(mrNumber, "Task is ReadyToStart step status : ", "Task is ReadyToStart", OutputPath, page);
                    return false;
                }
                else
                {
                    return false;
                }               
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber,"Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }
        private async Task<bool> HandleTaskAsync(IPage page,string mrNumber, string taskToFind)
        {
            try
            {
                var taskCellLocator = page.Locator("td[aria-describedby='grid_taskName']").Filter(new LocatorFilterOptions
                {
                    HasTextString = taskToFind
                });
                var row = page.Locator("table tr").Filter(new LocatorFilterOptions { Has = taskCellLocator });

                var lastColumn = row.Locator("td[aria-describedby='grid_isActionable']");
                string isActionable = (await lastColumn.InnerTextAsync()).Trim();

                if (!isActionable.Equals("true", StringComparison.OrdinalIgnoreCase))
                {
                    await UpdateStatus(mrNumber,$"{taskToFind} step status : ", $"{taskToFind} is not actionable (false)",OutputPath, page);
                    return false;
                }
                await row.Locator("td[aria-describedby='grid_taskName']").ClickAsync();
                return true;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> StartDecryptionAsync(IPage page,string mrNumber, string decryptionKey)
        {
            try
            {
                await page.EvaluateAsync("window.scrollBy(0,900);");
                await page.FillAsync("#txtDecryptionkey", decryptionKey);
                await OverrideConfirmAsync(page);
                var decryptButton = await page.QuerySelectorAsync("#btnDecrpytData");
                if (decryptButton == null)
                {
                    lblstatus.Text = "Decrypt button not found.";
                    await UpdateStatus(mrNumber, "Pre-Migration step status : ", "Decrypt button not found.", OutputPath, page);
                    return false;
                }
                await page.ClickAsync("#btnDecrpytData");
                await UpdateStatus(mrNumber, "Pre-Migration step status : ", " Decryption started", OutputPath, page);
                return true;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> MonitorPreMigrationAsync(IPage page, string mrNumber)
        {
            try
            {
                bool result = await WaitForProcessAsync(page, mrNumber, "#btnPreMigrationStatus", "#spnPreMigration", "PreMigration");
                return result;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        // ============================
        // Step 7: Unpack Data
        // ============================
        private async Task<bool> MonitorUnpackDataAsync(IPage page, string mrNumber)
        {
            try
            {
                bool result = await WaitForProcessAsync(page, mrNumber, "#btnUnPackStatus", "#spnUnpack", "Unpack Data");
                return result;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> MoniterVerifyDataOnCloud(IPage page, string mrNumber)
        {
            try
            {
                await OverrideConfirmAsync(page);
                await page.ClickAsync("#btnVerifyData");
                await Task.Delay(60000);
                var element = page.Locator("#spnVerifyData");
                await element.WaitForAsync();
                var status = await element.InnerTextAsync();
                string color = await element.EvaluateAsync<string>("el => getComputedStyle(el).color");
                if (status.Contains("SUCCESS") && color == "rgb(112, 173, 71)")
                {
                    await UpdateStatus(mrNumber, "Verify Data on cloud status : ", " Verify Data on cloud SUCCESS", OutputPath, page);
                    return true;
                }
                else if (status.Contains("FAILED"))
                {
                    await UpdateStatus(mrNumber, "Verify Data on cloud status : ", " Verify Data on cloud FAILED", OutputPath, page);
                    return false;
                }
                await UpdateStatus(mrNumber, "Verify Data on cloud status : ", status, OutputPath, page);
                return true;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> MoniterESISGeneration(IPage page, string mrNumber)
        {
            try
            {
                await OverrideConfirmAsync(page);
                await page.ClickAsync("#btnESISGeneration");
                bool result = await WaitForProcessAsync(page, mrNumber, "#btnESISGeneration", "#spnESIS", "ESIS Generation");
                return result;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> FetchCulterDetailes(IPage page, string mrNumber)
        {
            try
            {
                await Task.Delay(1000);
                var button = await page.QuerySelectorAsync("#btnFetchClusterStatus");
                if (button != null && await button.IsVisibleAsync())
                {
                    const int maxAttempts = 3;
                    for (int attempt = 0; attempt <= maxAttempts; attempt++)
                    {
                        await OverrideConfirmAsync(page);
                        await button.ClickAsync();
                        await Task.Delay(600000);
                        if (await IsClusterTableFilled(page,mrNumber))
                        {
                            await UpdateStatus(mrNumber, "Cluster table detailes fetching status : ", "Success", OutputPath, page);
                            return await MoniterVerifyDataOnCloud(page, mrNumber);
                        }
                        await UpdateStatus(mrNumber, "Cluster table detailes fetching status : ", "In-Progress", OutputPath, page);
                    }
                    await UpdateStatus(mrNumber, "Cluster table detailes fetching status : ", "Cluster detailes not fetched with in the time limit.", OutputPath, page);
                    return false;
                }
                await UpdateStatus(mrNumber, "Cluster table detailes fetching status : ", "Checking....", OutputPath, page);
                return await MoniterVerifyDataOnCloud(page, mrNumber);
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> IsClusterTableFilled(IPage page, string mrNumber)
        {
            try
            {
                var rows = await page.QuerySelectorAllAsync("#gridNodeList tr:not(.jqgfirstrow)");
                foreach (var row in rows)
                {
                    var cells = await row.QuerySelectorAllAsync("td");
                    for (int i = 1; i < cells.Count; i++)
                    {
                        var text = await cells[i].InnerTextAsync();
                        if (!string.IsNullOrWhiteSpace(text))
                            return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> ValidateStatusAsync(IPage page, string selector, string expectedText, string mrNumber)
        {
            try
            {
                var element = page.Locator(selector);
                await element.WaitForAsync();
                string message = await element.InnerTextAsync();
                string color = await element.EvaluateAsync<string>("el => getComputedStyle(el).color");
                return message.Contains(expectedText) && color == "rgb(112, 173, 71)";
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }
        private async Task<bool> AllNodesStatusAsyn(IPage page, string mrNumber)
        {
            try
            {
                await page.ClickAsync("#btn_gridNodeList");
                await OverrideConfirmAsync(page);
                await page.ClickAsync("#btnMigrateSelectedNodes");
                await UpdateStatus(mrNumber,"Node Migration step status : ", "In-Progress", OutputPath,page);
                await Task.Delay(1000);
                var timeout = DateTime.Now.AddMinutes(30);
                while (DateTime.Now < timeout)
                {
                    var NodeStatus = new List<(string columntext1, string columntext2)>();
                    await OverrideConfirmAsync(page);
                    await page.ClickAsync("#btnFetchCluster");
                    await UpdateStatus(mrNumber,"Refresh Node button status : ", "Refresh Node Status button clicked waiting to get all nodes status",OutputPath, page);
                    await page.WaitForTimeoutAsync(300000);
                    var rows = await page.QuerySelectorAllAsync("#gridNodeList tr:not(.jqgfirstrow)");
                    foreach (var row in rows)
                    {
                        var cells = await row.QuerySelectorAllAsync("td");
                        if (cells.Count() >= 3)
                        {
                            var NodeColumn = await cells[1].InnerTextAsync();
                            var StatusColumn = await cells[3].InnerTextAsync();
                            NodeStatus.Add((NodeColumn, StatusColumn));
                        }
                    }
                    AllNodesStatus.Clear();
                    foreach (var status in NodeStatus)
                    {
                        AllNodesStatus.AppendLine($"{status.columntext1} = {status.columntext2}");

                    }
                    await UpdateStatus(mrNumber,"Cluster Table Nodes status : ", AllNodesStatus.ToString(), OutputPath, page);
                }
                return false;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task<bool> WaitForProcessAsync(IPage page, string mrNumber, string buttonSelector, string statusSelector, string processName)
        {
            try
            {
                var deadline = DateTime.Now.AddHours(2);
                while (DateTime.Now < deadline)
                {
                    await page.WaitForTimeoutAsync(300000); // wait 5 mins

                    var button = await page.QuerySelectorAsync(buttonSelector);
                    if (button != null)
                    {
                        await OverrideConfirmAsync(page);
                        await button.ClickAsync();
                    }

                    var element = page.Locator(statusSelector);
                    await element.WaitForAsync(new LocatorWaitForOptions { Timeout = 30000 });

                    string status = await element.InnerTextAsync();
                    string color = await element.EvaluateAsync<string>("el => getComputedStyle(el).color");

                    if (status.Contains("SUCCESS") && color.Contains("112"))
                    {
                        await UpdateStatus(mrNumber,$"{processName} status :", " SUCCESS", OutputPath, page);
                        return true;
                    }

                    if (status.Contains("FAILED"))
                    {
                        await UpdateStatus(mrNumber, $"{processName} status :", " FAILED", OutputPath, page);
                        return false;
                    }

                    await UpdateStatus(mrNumber, $"{processName} status :", status, OutputPath, page);
                }

                await UpdateStatus(mrNumber, $"{processName} status :","TIMEOUT", OutputPath, page);
                return false;
            }
            catch (Exception ex)
            {
                await UpdateStatus(mrNumber, "Exception : ", ex.Message, OutputPath, page);
                return false;
            }
        }

        private async Task OverrideConfirmAsync(IPage page)
        {
            await page.EvaluateAsync(@"() => {
                window.confirm = function(message){
                    console.log('Confirm message:', message);
                    return true;
                };
            }");
        }
        private static void DeleteFilesInHolder(string folderPath)
        {
            if (Directory.Exists(folderPath)) 
            {
                string[] files = Directory.GetFiles(folderPath);
                foreach (string file in files) 
                {
                    File.Delete(file);
                }
            }
        }
        private async Task UpdateStatus(string mrNumber, string stepName, string message, string folderPath, IPage page)
        {
            try
            {
                string logFile = CreateMrLogFile(folderPath, mrNumber);
                if (string.IsNullOrEmpty(logFile))
                    return;
                string timeStamp = DateTime.Now.ToString("HH:mm:ss");
                string logLine = $"[{timeStamp}] {stepName} → {message}\n";
                // Write thread-safely so multiple MRs don't conflict
                lock (typeof(Form1))
                {
                    File.AppendAllText(logFile, logLine);
                }
            }
            catch (Exception ex)
            {
            }
        }

        private string CreateMrLogFile(string folderPath, string mrNumber)
        {
            try
            {
                // Ensure the folder exists
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);
                // Build log file name with date
                string logFileName = $"{mrNumber}_{DateTime.Now:yyyy-MM-dd}.txt";
                string fullPath = Path.Combine(folderPath, logFileName);
                // If first time, write header
                if (!File.Exists(fullPath))
                {
                    File.AppendAllText(fullPath,
                        $"================== {mrNumber} Log ({DateTime.Now:yyyy-MM-dd}) ==================\n");
                }
                return fullPath;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating log file for {mrNumber}: {ex.Message}");
                return string.Empty;
            }
        }

        private async Task CloseBrowserAsync(IBrowser browser, IPlaywright playwright, int portNumber)
        {
            try
            {
                if (browser != null)
                {
                    await browser.CloseAsync();
                }
                playwright.Dispose();
                foreach (var proc in Process.GetProcessesByName("msedge"))
                {
                    try
                    {
                        if (proc.HasExited)
                        {
                            string cmdLine = GetCommandLine(proc);
                            if (cmdLine.Contains($"--remote-debugging-port={portNumber}"))
                            {
                                proc.Kill();
                                break;
                            }
                        }
                    }
                    catch
                    {

                    }
                }
            }
            catch { }
        }

        private static string GetCommandLine(Process process)
        {
            try
            {
                using (var searcher = new System.Management.ManagementObjectSearcher($"SELECT CommandLine FROM Win32_Process WHERE ProcessId={process.Id}")) ;
                {
                    foreach(var obj in searcher.Get())
                    {
                        return obj["commandLine"]?.ToString() ?? string.Empty;
                    }

                }
            }
            catch
            {
                return string.Empty;
            }
            return string.Empty;
        }
        private void SetUiEnabled(bool enabled)
        {
            txtEmaUrl.Enabled = enabled;
            txtMrNumber.Enabled = enabled;
        }

        private void txtEmaUrl_TextChanged(object sender, EventArgs e)
        {

        }

        private void lblstatus_Click(object sender, EventArgs e)
        {

        }
        private void txtMrNumber_TextChanged(object sender, EventArgs e)
        {

        }
    }
}