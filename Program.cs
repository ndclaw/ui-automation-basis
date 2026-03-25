using System;
using System.Linq;
using System.Threading;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.Conditions;
using FlaUI.UIA3;

namespace UIAutomationBasis
{
    class Program
    {
        static void Main(string[] args)
        {
            // --- Configuration ---
            string appPath = @"C:\Path\To\Your\Application.exe";
            string username = "YourUsername";
            string password = "YourPassword";

            Console.WriteLine("--- Starting UI Automation ---");

            try
            {
                using (var automation = new UIA3Automation())
                {
                    // 1. Launch the Application
                    Console.WriteLine($"Launching {appPath}...");
                    var app = Application.Launch(appPath);

                    // 2. Perform Login
                    if (!PerformLogin(app, automation, username, password))
                    {
                        Console.WriteLine("Login failed. Exiting.");
                        return;
                    }

                    // 3. Navigate to and process the list
                    ProcessItemList(app, automation);

                    Console.WriteLine("--- Automation Complete ---");
                    // app.Close(); // Optional: Close the app when finished
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
            }

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        /// <summary>
        /// Handles the login process at app launch.
        /// </summary>
        static bool PerformLogin(Application app, UIA3Automation automation, string user, string pass)
        {
            Console.WriteLine("Attempting login...");

            // Get the login window (wait for it to appear)
            var mainWindow = app.GetMainWindow(automation, TimeSpan.FromSeconds(10));
            if (mainWindow == null) return false;

            // Find elements by AutomationId, Name, or ClassName
            // Note: Use 'FlaUInspect' tool to find these IDs
            var userField = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("UsernameTextBox"))?.AsTextBox();
            var passField = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("PasswordTextBox"))?.AsTextBox();
            var loginBtn = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("LoginButton"))?.AsButton();

            if (userField == null || passField == null || loginBtn == null)
            {
                Console.WriteLine("Could not find login fields. Check AutomationIDs.");
                return false;
            }

            // Enter credentials
            userField.Text = user;
            passField.Text = pass;

            // Click Login
            loginBtn.Invoke();

            // Wait for the login window to close or a main dashboard to appear
            // This is a simple way to "wait for login success"
            Thread.Sleep(2000); 

            return true;
        }

        /// <summary>
        /// Iterates through a list and processes each item.
        /// </summary>
        static void ProcessItemList(Application app, UIA3Automation automation)
        {
            Console.WriteLine("Processing list items...");

            var mainWindow = app.GetMainWindow(automation);
            
            // Find the list control
            var listControl = mainWindow.FindFirstDescendant(cf => cf.ByAutomationId("MyDataGrid"))?.AsListBox();
            if (listControl == null)
            {
                Console.WriteLine("List control not found.");
                return;
            }

            var items = listControl.Items;
            Console.WriteLine($"Found {items.Length} items to process.");

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                Console.WriteLine($"Processing Item {i + 1}: {item.Text}");

                // Select the item to trigger detail view or focus
                item.Select();
                
                // Perform sub-actions for this item
                ProcessSingleItemActions(mainWindow, automation);

                // Optional: Short pause between items
                Thread.Sleep(500);
            }
        }

        /// <summary>
        /// Performs specific actions (checkboxes, buttons) for the currently selected item.
        /// </summary>
        static void ProcessSingleItemActions(Window window, UIA3Automation automation)
        {
            // Example 1: Find and check a checkbox
            var myCheckbox = window.FindFirstDescendant(cf => cf.ByAutomationId("ProcessCheck"))?.AsCheckBox();
            if (myCheckbox != null)
            {
                if (myCheckbox.IsChecked == false)
                {
                    myCheckbox.IsChecked = true;
                    Console.WriteLine(" - Checked 'ProcessCheck'");
                }
            }

            // Example 2: Click a "Process" or "Save" button
            var actionButton = window.FindFirstDescendant(cf => cf.ByAutomationId("SaveItemButton"))?.AsButton();
            if (actionButton != null)
            {
                actionButton.Invoke();
                Console.WriteLine(" - Clicked 'SaveItemButton'");

                // Example 3: Wait for a specific condition (e.g., button becoming enabled again)
                // We use Retry.While to wait for a state change without hard-coded sleep
                FlaUI.Core.Tools.Retry.WhileTrue(() => actionButton.IsEnabled == false, 
                    timeout: TimeSpan.FromSeconds(5), 
                    interval: TimeSpan.FromMilliseconds(500));
            }
        }
    }
}
