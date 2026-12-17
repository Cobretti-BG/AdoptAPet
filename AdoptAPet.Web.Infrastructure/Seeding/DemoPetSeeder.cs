
namespace AdoptAPet.Web.Infrastructure.Seeding
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;

    using Data;
    using Data.Models;
    using Data.Models.Enums;

    public static class DemoPetSeeder
    {
        private const string DemoImagesBaseUrl = "https://petkov-sz.com/adopt-a-pet/";
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using IServiceScope scope = serviceProvider.CreateScope();

            UserManager<ApplicationUser> userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

            ApplicationDbContext context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            ApplicationUser owner1 = await GetOrCreateDemoOwnerAsync(userManager, "demo.owner1@adoptapet.example");

            ApplicationUser owner2 = await GetOrCreateDemoOwnerAsync(userManager, "demo.owner2@adoptapet.example");

            ApplicationUser owner3 = await GetOrCreateDemoOwnerAsync(userManager, "demo.owner3@adoptapet.example");


            var demoPets = new[]
            {
                // Owner 1 — 5 dogs and 4 cats
                CreateDemoPet("Buddy", "Dog", "Labrador Retriever",
                    PetGender.Male, new(2023, 5, 12), "Golden",
                    "Buddy is a friendly, playful Labrador who loves walks and meeting new people. He would make a wonderful family companion.",
                    "Sofia", owner1.Id, GetDemoImageUrl("buddy")),
        
                CreateDemoPet("Max", "Dog", "German Shepherd",
                    PetGender.Male, new(2022, 8, 15), "Black and tan",
                    "Max is an intelligent and loyal dog who enjoys training, outdoor adventures, and spending time with his people.",
                    "Plovdiv", owner1.Id, GetDemoImageUrl("max")),
        
                CreateDemoPet("Bella", "Dog", "Golden Retriever",
                    PetGender.Female, new(2024, 2, 10), "Golden",
                    "Bella is a gentle and affectionate young dog who loves playing with toys and receiving attention.",
                    "Varna", owner1.Id, GetDemoImageUrl("bella")),
        
                CreateDemoPet("Rocky", "Dog", "Mixed breed",
                    PetGender.Male, new(2021, 11, 20), "Brown and white",
                    "Rocky is an energetic and curious dog who would love an active family and plenty of outdoor activities.",
                    "Burgas", owner1.Id, GetDemoImageUrl("rocky")),
        
                CreateDemoPet("Charlie", "Dog", "Beagle",
                    PetGender.Male, new(2023, 7, 8), "Tricolor",
                    "Charlie is a cheerful Beagle with a curious nose and a playful personality. He enjoys exploring and making friends.",
                    "Ruse", owner1.Id, GetDemoImageUrl("charlie")),
        
                CreateDemoPet("Luna", "Cat", "British Shorthair",
                    PetGender.Female, new(2023, 4, 18), "Blue-gray",
                    "Luna is a calm and affectionate cat who enjoys sunny windowsills, quiet afternoons, and gentle cuddles.",
                    "Sofia", owner1.Id, GetDemoImageUrl("luna")),
        
                CreateDemoPet("Oliver", "Cat", "European Shorthair",
                    PetGender.Male, new(2024, 6, 3), "Tabby",
                    "Oliver is a curious and friendly cat who loves interactive toys and spending time near his favorite people.",
                    "Plovdiv", owner1.Id, GetDemoImageUrl("oliver")),
        
                CreateDemoPet("Nala", "Cat", "Maine Coon",
                    PetGender.Female, new(2022, 9, 14), "Brown tabby",
                    "Nala is a gentle, sociable cat with a beautiful fluffy coat. She enjoys company and having places to climb.",
                    "Veliko Tarnovo", owner1.Id, GetDemoImageUrl("nala")),
        
                CreateDemoPet("Simba", "Cat", "Domestic Shorthair",
                    PetGender.Male, new(2024, 1, 25), "Ginger",
                    "Simba is a playful ginger cat who enjoys chasing toys, exploring cardboard boxes, and taking long naps.",
                    "Stara Zagora", owner1.Id, GetDemoImageUrl("simba")),
        
                // Owner 2 — 5 dogs and 3 cats
                CreateDemoPet("Daisy", "Dog", "Cocker Spaniel",
                    PetGender.Female, new(2023, 3, 9), "Golden",
                    "Daisy is a sweet and sociable dog who loves gentle walks, games, and spending time with her family.",
                    "Pleven", owner2.Id, GetDemoImageUrl("daisy")),
        
                CreateDemoPet("Bruno", "Dog", "Rottweiler",
                    PetGender.Male, new(2021, 6, 11), "Black and tan",
                    "Bruno is a confident and loyal dog who would thrive with an experienced owner offering consistent training and exercise.",
                    "Sofia", owner2.Id, GetDemoImageUrl("bruno")),
        
                CreateDemoPet("Archie", "Dog", "Border Collie",
                    PetGender.Male, new(2023, 10, 5), "Black and white",
                    "Archie is a bright and energetic Border Collie who loves learning new tricks and staying active.",
                    "Gabrovo", owner2.Id, GetDemoImageUrl("archie")),
        
                CreateDemoPet("Rex", "Dog", "Mixed breed",
                    PetGender.Male, new(2022, 12, 17), "Black",
                    "Rex is a friendly rescue dog with a big heart. He enjoys outdoor walks and would love a patient, caring home.",
                    "Dobrich", owner2.Id, GetDemoImageUrl("rex")),
        
                CreateDemoPet("Milo", "Dog", "Jack Russell Terrier",
                    PetGender.Male, new(2024, 4, 22), "White and brown",
                    "Milo is a lively little dog who loves adventures, games, and discovering new places.",
                    "Blagoevgrad", owner2.Id, GetDemoImageUrl("milo")),
        
                CreateDemoPet("Cleo", "Cat", "Siamese",
                    PetGender.Female, new(2023, 8, 7), "Cream and brown",
                    "Cleo is an expressive and affectionate cat who enjoys attention, conversation, and cozy places to rest.",
                    "Varna", owner2.Id, GetDemoImageUrl("cleo")),
        
                CreateDemoPet("Misty", "Cat", "Russian Blue",
                    PetGender.Female, new(2022, 5, 19), "Blue-gray",
                    "Misty is a gentle and somewhat reserved cat who enjoys a peaceful environment and building trust with her people.",
                    "Burgas", owner2.Id, GetDemoImageUrl("misty")),
        
                CreateDemoPet("Leo", "Cat", "Mixed breed",
                    PetGender.Male, new(2024, 7, 13), "Black and white",
                    "Leo is a curious and playful young cat who loves climbing, exploring, and chasing feather toys.",
                    "Shumen", owner2.Id, GetDemoImageUrl("leo")),
        
                // Owner 3 — 1 cat, 3 rabbits, 3 birds and 1 guinea pig
                CreateDemoPet("Mimi", "Cat", "Persian",
                    PetGender.Female, new(2021, 3, 16), "White",
                    "Mimi is a calm and affectionate Persian cat who enjoys peaceful surroundings and regular grooming.",
                    "Sofia", owner3.Id, GetDemoImageUrl("mimi")),
        
                CreateDemoPet("Snowball", "Rabbit", "Dwarf rabbit",
                    PetGender.Female, new(2024, 2, 14), "White",
                    "Snowball is a gentle little rabbit who enjoys exploring safe spaces, eating fresh hay, and relaxing in quiet surroundings.",
                    "Plovdiv", owner3.Id, GetDemoImageUrl("snowball")),
        
                CreateDemoPet("Oreo", "Rabbit", "Dutch rabbit",
                    PetGender.Male, new(2023, 9, 2), "Black and white",
                    "Oreo is a curious and friendly rabbit who enjoys enrichment toys, tunnels, and plenty of space to hop around.",
                    "Ruse", owner3.Id, GetDemoImageUrl("oreo")),
        
                CreateDemoPet("Coco", "Rabbit", "Lionhead rabbit",
                    PetGender.Female, new(2024, 5, 28), "Light brown",
                    "Coco is an adorable Lionhead rabbit with a fluffy mane. She enjoys gentle interaction and exploring her environment.",
                    "Varna", owner3.Id, GetDemoImageUrl("coco")),
        
                CreateDemoPet("Kiwi", "Bird", "Budgerigar",
                    PetGender.Male, new(2024, 3, 12), "Green and yellow",
                    "Kiwi is a lively budgerigar who loves chirping, playing with toys, and interacting with familiar people.",
                    "Sofia", owner3.Id, GetDemoImageUrl("kiwi")),
        
                CreateDemoPet("Rio", "Bird", "Cockatiel",
                    PetGender.Male, new(2023, 7, 21), "Gray and yellow",
                    "Rio is a friendly cockatiel who enjoys whistling, exploring bird-safe surroundings, and spending time with people.",
                    "Stara Zagora", owner3.Id, GetDemoImageUrl("rio")),
        
                CreateDemoPet("Sunny", "Bird", "Lovebird",
                    PetGender.Female, new(2024, 1, 19), "Green and peach",
                    "Sunny is an energetic and curious lovebird who needs daily enrichment, attention, and a suitable bird-safe home.",
                    "Burgas", owner3.Id, GetDemoImageUrl("sunny")),
        
                CreateDemoPet("Peanut", "Guinea Pig", "Short-haired",
                    PetGender.Male, new(2024, 6, 5), "Brown and white",
                    "Peanut is a gentle guinea pig who enjoys fresh hay, vegetables, hiding places, and the company of other compatible guinea pigs.",
                    "Veliko Tarnovo", owner3.Id, GetDemoImageUrl("peanut"))
            };
        
            // Retrieve existing demo pets in one database query.
            string[] demoOwnerIds =
            {
                owner1.Id,
                owner2.Id,
                owner3.Id
            };

            List<Pet> existingPets = await context.Pets
                .Where(p => demoOwnerIds.Contains(p.OwnerId))
                .ToListAsync();

            foreach (Pet demoPet in demoPets)
            {
                Pet? existing = existingPets.FirstOrDefault(p =>
                    p.OwnerId == demoPet.OwnerId &&
                    p.Name == demoPet.Name &&
                    p.Species == demoPet.Species);

                if (existing == null)
                {
                    context.Pets.Add(demoPet);
                }

                /* To be able to update the domain where the demo images are hosted */
                else if (existing.ImageUrl != demoPet.ImageUrl)
                {
                    existing.ImageUrl = demoPet.ImageUrl;
                }

            }

            await context.SaveChangesAsync();

        }


        private static Pet CreateDemoPet(
            string name,
            string species,
            string breed,
            PetGender gender,
            DateTime dateOfBirth,
            string color,
            string description,
            string location,
            string ownerId,
            string? imageUrl = null,
            PetStatus status = PetStatus.Available)
        {
            return new Pet
            {
                Name = name,
                Species = species,
                Breed = breed,
                Gender = gender,
                DateOfBirth = dateOfBirth,
                Color = color,
                Description = description,
                Location = location,
                OwnerId = ownerId,
                ImageUrl = imageUrl,
                Status = status
            };
        }

        private static string GetDemoImageUrl(string petName)
        {
            return $"{DemoImagesBaseUrl}{petName.ToLowerInvariant()}.jpeg";
        }

        private static async Task<ApplicationUser> GetOrCreateDemoOwnerAsync(UserManager<ApplicationUser> userManager, string email)
        {
            ApplicationUser? owner = await userManager.FindByEmailAsync(email);

            if (owner != null)
            {
                return owner;
            }

            owner = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            IdentityResult result = await userManager.CreateAsync(owner);

            if (!result.Succeeded)
            {
                string errors = string.Join("; ", result.Errors.Select(error => error.Description));

                throw new InvalidOperationException($"Failed to create demo owner '{email}': {errors}");
            }

            return owner;
        }
    }
}