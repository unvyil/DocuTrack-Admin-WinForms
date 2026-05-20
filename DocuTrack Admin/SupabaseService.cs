using System;
using System.Net.Http;

namespace DocuTrack_Admin
{
    public static class SupabaseService
    {
        private static readonly string SupabaseUrl = "https://pdrohxqeibakarmqrnvu.supabase.co";

        private static readonly string AnonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InBkcm9oeHFlaWJha2FybXFybnZ1Iiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzkxOTcyMzcsImV4cCI6MjA5NDc3MzIzN30.AV8q3hEvzyNJSczhkPOuSnC8v9_W5D0ekyMiW6mRsQ4";

        public static HttpClient CreateClient()
        {
            var client = new HttpClient();

            client.BaseAddress = new Uri(SupabaseUrl + "/rest/v1/");

            client.DefaultRequestHeaders.Add("apikey", AnonKey);
            client.DefaultRequestHeaders.Add("Authorization", "Bearer " + AnonKey);
            client.DefaultRequestHeaders.Add("Prefer", "return=representation");

            return client;
        }
    }
}