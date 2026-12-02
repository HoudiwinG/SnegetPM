using Microsoft.AspNetCore.Identity; var hasher = new PasswordHasher<string>(); Console.Write(hasher.HashPassword("demo", args[0]));
