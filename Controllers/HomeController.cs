using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UsoApi.Models;
using System;
using System.IO;
using System.Net;
using Newtonsoft.Json.Linq;
using API_CLIMA.Models;

namespace UsoApi.Controllers;

public class HomeController : Controller
{
    private readonly Microsoft.Extensions.Logging.ILogger<HomeController> _logger;

    public HomeController(Microsoft.Extensions.Logging.ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public Microsoft.AspNetCore.Mvc.IActionResult Index()
    {
        return View();
    }

    [Microsoft.AspNetCore.Mvc.HttpPost]
    public IActionResult Index(string ciudad)
    {
        // Creamos el cliente HTTP usando el namespace completo
        HttpClient client = new System.Net.Http.HttpClient();
        
        // 1) Geocoding: URL para buscar coordenadas por ciudad y Llamada GET para obtener el resultado
        string urlGeo = $"https://geocoding-api.open-meteo.com/v1/search?name={ciudad}&count=1&language=es&format=json";
        HttpResponseMessage geoResponse = client.GetAsync(urlGeo).Result;
       
        //Chequeo la respuesta para saber si obtuvo 200 ok
        if (!geoResponse.IsSuccessStatusCode)
        {
            ViewBag.Mensaje = "Error al buscar la ciudad.";
            return View();
        }
       //  Leemos el cuerpo de la respuesta de la API como texto
        string geoJson = geoResponse.Content.ReadAsStringAsync().Result;

        // Parsear JSON usando Newtonsoft.Json.Linq
        Newtonsoft.Json.Linq.JObject datosGeo = Newtonsoft.Json.Linq.JObject.Parse(geoJson);

        if (datosGeo["results"] == null || !datosGeo["results"].HasValues)
        {
            ViewBag.Mensaje = $"No se encontraron coordenadas para '{ciudad}'.";
            return View();
        }
        //Extraemos latitud y longitud del primer resultado del json devuelto
        Clima climaCiudad = Objeto.StringToObject<Clima>(datosGeo["results"][0].ToString());
        
        //Convertimos los números a string y reemplazamos coma por punto
        string latStr = climaCiudad.latitude.Replace(',', '.');
        string lonStr = climaCiudad.longitude.Replace(',', '.');

        // 2) Clima: URL para obtener datos del clima
        string urlClima = $"https://api.open-meteo.com/v1/forecast?latitude={latStr}&longitude={lonStr}&current_weather=true";

        System.Net.Http.HttpResponseMessage climaResponse = client.GetAsync(urlClima).Result;

        if (!climaResponse.IsSuccessStatusCode)
        {
            ViewBag.Mensaje = "Error al obtener los datos del clima.";
            return View();
        }


        string climaJson = climaResponse.Content.ReadAsStringAsync().Result;

        Newtonsoft.Json.Linq.JObject dc = Newtonsoft.Json.Linq.JObject.Parse(climaJson);
        Clima datosClima = Objeto.StringToObject<Clima>(dc["current_weather"].ToString());
        // Guardamos en ViewBag los valores que mostraremos en la vista Resultado
        ViewBag.Ciudad = ciudad;
        ViewBag.Latitud = climaCiudad.latitude;
        ViewBag.Longitud = climaCiudad.latitude;
        ViewBag.Temperatura = datosClima.temperature;
        ViewBag.Viento = datosClima.windspeed;
        ViewBag.DireccionViento = datosClima.winddirection;

        return View("Resultado");
    }
}
