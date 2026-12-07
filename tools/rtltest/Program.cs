using System.Text.Json;
var input = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(args[0]));
var output = input.Select(s => HebrewKids.HebrewText.Prepare(s) ?? s).ToList();
File.WriteAllText(args[1], JsonSerializer.Serialize(output));
