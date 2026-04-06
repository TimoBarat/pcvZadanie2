using System;
using System.Net.Sockets;
using System.Text;
using System.IO;

class Program
{
    const string SERVER_IP = "127.0.0.1"; // pripoji sa na tvoj PC
    const int SERVER_PORT = 9000;

    static void Main()
    {
        try
        {
            using (TcpClient client = new TcpClient(SERVER_IP, SERVER_PORT))
            using (NetworkStream stream = client.GetStream())
            {
                Console.WriteLine("Pripojený na server");

                while (true)
                {
                    Console.Write("> ");
                    string input = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(input))
                        continue;

                    string[] parts = input.Split(' ');

                    switch (parts[0].ToLower())
                    {
                        case "list":
                            ListFiles(stream);
                            break;

                        case "get":
                            if (parts.Length < 2)
                            {
                                Console.WriteLine("Pouzitie: get <hash>");
                                break;
                            }
                            GetFile(stream, parts[1]);
                            break;

                        case "upload":
                            if (parts.Length < 3)
                            {
                                Console.WriteLine("Pouzitie: upload <subor> <description>");
                                break;
                            }
                            UploadFile(stream, parts[1], parts[2]);
                            break;

                        case "delete":
                            if (parts.Length < 2)
                            {
                                Console.WriteLine("Pouzitie: delete <hash>");
                                break;
                            }
                            DeleteFile(stream, parts[1]);
                            break;

                        case "exit":
                            return;

                        default:
                            Console.WriteLine("Neznamy prikaz");
                            break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Chyba: " + ex.Message);
        }
    }

    static string ReadLine(NetworkStream stream)
    {
        StringBuilder sb = new StringBuilder();
        while (true)
        {
            int b = stream.ReadByte();
            if (b == -1 || b == '\n') break;
            sb.Append((char)b);
        }
        return sb.ToString();
    }

    static void ListFiles(NetworkStream stream)
    {
        stream.Write(Encoding.UTF8.GetBytes("LIST\n"));

        string header = ReadLine(stream);
        Console.WriteLine(header);

        if (!header.StartsWith("200")) return;

        int count = int.Parse(header.Split(' ')[2]);

        for (int i = 0; i < count; i++)
        {
            Console.WriteLine(ReadLine(stream));
        }
    }

    static void GetFile(NetworkStream stream, string hash)
    {
        stream.Write(Encoding.UTF8.GetBytes($"GET {hash}\n"));

        string header = ReadLine(stream);
        Console.WriteLine(header);

        if (!header.StartsWith("200")) return;

        string[] parts = header.Split(' ', 4);
        int length = int.Parse(parts[2]);
        string description = parts[3];

        byte[] data = new byte[length];
        int totalRead = 0;
        while (totalRead < length)
        {
            int read = stream.Read(data, totalRead, length - totalRead);
            if (read == 0) break;
            totalRead += read;
        }

        string fileName = "down_" + description;
        File.WriteAllBytes(fileName, data);

        Console.WriteLine("Uložené: " + fileName);
    }

    static void UploadFile(NetworkStream stream, string path, string description)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine("Subor neexistuje: " + path);
            return;
        }

        byte[] data = File.ReadAllBytes(path);
        string header = $"UPLOAD {data.Length} {description}\n";
        stream.Write(Encoding.UTF8.GetBytes(header));
        stream.Write(data);

        string response = ReadLine(stream);
        Console.WriteLine(response);
    }

    static void DeleteFile(NetworkStream stream, string hash)
    {
        stream.Write(Encoding.UTF8.GetBytes($"DELETE {hash}\n"));
        string response = ReadLine(stream);
        Console.WriteLine(response);
    }
}