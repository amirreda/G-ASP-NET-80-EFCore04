using Microsoft.EntityFrameworkCore;
using NationalBankSystem.Data;
using NationalBankSystem.Models;

namespace NationalBankSystem
{
    internal class Program
    {
        static void Main(string[] args)
        {
            using var context = new BankDbContext();

            while (true)
            {
                Console.Clear();
                Console.WriteLine("National Bank Management");
                Console.WriteLine("======================================");
                Console.WriteLine("1) Add a new Customer");
                Console.WriteLine("2) Open a new Account for a Customer");
                Console.WriteLine("3) Update Account Status (Active / Closed)");
                Console.WriteLine("4) Remove an Account from a Customer");
                Console.WriteLine("5) List all Customers (with accounts)");
                Console.WriteLine("0) Exit");
                Console.Write("\nEnter choice: ");

                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        AddCustomer(context);
                        break;
                    case "2":
                        OpenAccount(context);
                        break;
                    case "3":
                        UpdateAccountStatus(context);
                        break;
                    case "4":
                        RemoveAccountFromCustomer(context);
                        break;
                    case "5":
                        ListCustomers(context);
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("\nInvalid choice. Please enter a number from 0 to 5.");
                        Pause();
                        break;
                }
            }
        }

        static void AddCustomer(BankDbContext context)
        {
            Console.WriteLine("\nAdd New Customer");

            string fullName = ReadRequiredString("Full Name: ");
            string nationalId = ReadRequiredString("National ID: ");
            DateTime dob = ReadDate("Date of Birth (yyyy-MM-dd): ");
            string email = ReadRequiredString("Email: ");
            string phone = ReadRequiredString("Phone: ");
            string address = ReadRequiredString("Address: ");

            Console.WriteLine("Customer Type:");
            Console.WriteLine("1) Individual");
            Console.WriteLine("2) Business");
            int typeChoice = ReadOption("Choice: ", 1, 2);
            string customerType = typeChoice == 1 ? "Individual" : "Business";

            var customer = new Customer
            {
                FullName = fullName,
                NationalId = nationalId,
                DateOfBirth = dob,
                Email = email,
                PhoneNumber = phone,
                Address = address,
                CustomerType = customerType
            };

            context.Customers.Add(customer);
            context.SaveChanges();

            Console.WriteLine($"Customer created successfully. CustomerId = {customer.Id}");
            Pause();
        }

        static void OpenAccount(BankDbContext context)
        {
            Console.WriteLine("\nOpen New Account");

            string accountNumber = ReadRequiredString("Account Number: ");

            Console.WriteLine("Account Type:");
            Console.WriteLine("1) Savings");
            Console.WriteLine("2) Current");
            Console.WriteLine("3) Business");
            int accTypeChoice = ReadOption("Choice: ", 1, 3);
            string accountType = accTypeChoice switch
            {
                1 => "Savings",
                2 => "Current",
                _ => "Business"
            };

            string branchCode = ReadRequiredString("Branch Code: ");
            int customerId = ReadInt("Customer Id: ");

            Console.WriteLine("Ownership Role:");
            Console.WriteLine("1) Primary");
            Console.WriteLine("2) CoHolder");
            int roleChoice = ReadOption("Choice: ", 1, 2);
            string ownershipType = roleChoice == 1 ? "Primary" : "CoHolder";

            Console.WriteLine($"Validating branch '{branchCode}' and customer #{customerId}...");

            var branch = context.Branches.Find(branchCode);
            if (branch == null)
            {
                Console.WriteLine($"Branch '{branchCode}' does not exist.");
                Pause();
                return;
            }

            var customer = context.Customers.Find(customerId);
            if (customer == null)
            {
                Console.WriteLine($"Customer #{customerId} does not exist.");
                Pause();
                return;
            }

            var account = context.Accounts.Find(accountNumber);
            if (account == null)
            {
                account = new Account
                {
                    AccountNumber = accountNumber,
                    AccountType = accountType,
                    CurrentBalance = 0,
                    OpeningDate = DateTime.Now,
                    BranchCode = branchCode
                };
                context.Accounts.Add(account);
            }

            bool alreadyLinked = context.CustomerAccounts
                .Any(ca => ca.CustomerId == customerId && ca.AccountNumber == accountNumber);

            if (alreadyLinked)
            {
                Console.WriteLine($"Customer {customerId} is already linked to account '{accountNumber}'.");
                Pause();
                return;
            }

            var customerAccount = new CustomerAccount
            {
                CustomerId = customerId,
                AccountNumber = accountNumber,
                OwnershipType = ownershipType,
                OwnershipStartDate = DateTime.Now,
                AccountStatus = "Active"
            };

            context.CustomerAccounts.Add(customerAccount);
            context.SaveChanges();

            Console.WriteLine($"Account '{accountNumber}' created and linked to customer {customerId} as {ownershipType} owner.");
            Pause();
        }

        static void UpdateAccountStatus(BankDbContext context)
        {
            Console.WriteLine("\nUpdate Account Status");

            string accountNumber = ReadRequiredString("Account Number: ");
            int customerId = ReadInt("Customer Id: ");

            var link = context.CustomerAccounts
                .FirstOrDefault(ca => ca.AccountNumber == accountNumber && ca.CustomerId == customerId);

            if (link == null)
            {
                Console.WriteLine("Account or customer link not found.");
                Pause();
                return;
            }

            Console.WriteLine("New Status:");
            Console.WriteLine("1) Active");
            Console.WriteLine("2) Closed");
            int statusChoice = ReadOption("Choice: ", 1, 2);
            link.AccountStatus = statusChoice == 1 ? "Active" : "Closed";

            context.SaveChanges();

            Console.WriteLine($"Status updated to {link.AccountStatus}.");
            Pause();
        }

        static void RemoveAccountFromCustomer(BankDbContext context)
        {
            Console.WriteLine("\nRemove Account From Customer");

            string accountNumber = ReadRequiredString("Account Number: ");
            int customerId = ReadInt("Customer Id: ");

            var link = context.CustomerAccounts
                .FirstOrDefault(ca => ca.AccountNumber == accountNumber && ca.CustomerId == customerId);

            if (link == null)
            {
                Console.WriteLine("Account or customer link not found.");
                Pause();
                return;
            }

            context.CustomerAccounts.Remove(link);
            context.SaveChanges();
            Console.WriteLine("Ownership link deleted.");

            bool hasOtherOwners = context.CustomerAccounts.Any(ca => ca.AccountNumber == accountNumber);
            if (!hasOtherOwners)
            {
                var account = context.Accounts.Find(accountNumber);
                if (account != null)
                {
                    context.Accounts.Remove(account);
                    context.SaveChanges();
                    Console.WriteLine($"That was the last owner, account '{accountNumber}' was also removed.");
                }
            }

            Pause();
        }

        static void ListCustomers(BankDbContext context)
        {
            Console.WriteLine("\nAll Customers");

            var customers = context.Customers
                .Include(c => c.CustomerAccounts)
                    .ThenInclude(ca => ca.Account)
                        .ThenInclude(a => a.Branch)
                .ToList();

            if (customers.Count == 0)
            {
                Console.WriteLine("No customers found.");
                Pause();
                return;
            }

            foreach (var c in customers)
            {
                Console.WriteLine($"#{c.Id} {c.FullName} ({c.CustomerType})");

                if (c.CustomerAccounts.Count == 0)
                {
                    Console.WriteLine("  (no accounts)");
                }
                else
                {
                    foreach (var ca in c.CustomerAccounts)
                    {
                        var acc = ca.Account;
                        Console.WriteLine($"  {acc.AccountNumber} {acc.AccountType} Balance: {acc.CurrentBalance:N2} {ca.OwnershipType} {ca.AccountStatus} @{acc.Branch.Name}");
                    }
                }
            }

            Pause();
        }

        static string ReadRequiredString(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(input))
                    return input;

                Console.WriteLine("Input cannot be empty. Try again.");
            }
        }

        static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value))
                    return value;

                Console.WriteLine("Invalid number. Please enter a valid integer.");
            }
        }

        static int ReadOption(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max)
                    return value;

                Console.WriteLine($"Invalid choice. Enter a number between {min} and {max}.");
            }
        }

        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (DateTime.TryParse(Console.ReadLine(), out DateTime date))
                    return date;

                Console.WriteLine("Invalid date format. Use yyyy-MM-dd.");
            }
        }

        static void Pause()
        {
            Console.WriteLine("Press any key to return to the menu...");
            Console.ReadKey(true);
        }
    }
}