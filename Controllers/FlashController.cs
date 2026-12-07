using AnzanMegaArithmetics.Models;
using AnzanMegaArithmetics.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AnzanMegaArithmetics.Controllers
{
    [Authorize]
    public class FlashController : Controller
    {
        private readonly IPruebasDBService _pruebasDBService;
        public FlashController(IPruebasDBService pruebasDBService) 
        {
            this._pruebasDBService = pruebasDBService;
        }

        [HttpGet]
        public IActionResult LimpiarFlashYDashboard()
        {
            HttpContext.Session.Remove("ConfFlash");
            HttpContext.Session.Remove("HistorialFlash");
            HttpContext.Session.Remove("ResultadoFlash");
            HttpContext.Session.Remove("SecuenciaNumeros");

            return RedirectToAction("Dashboard", "Dashboard");
        }

        [HttpGet]
        public IActionResult RegresarAConfiguracion(string modo) 
        {
            HttpContext.Session.Remove("SecuenciaNumeros");
            HttpContext.Session.Remove("ResultadoFlash");
            HttpContext.Session.Remove("HistorialFlash");
            if (!string.IsNullOrEmpty(modo) && modo.Contains("ictado"))
            {
                return RedirectToAction("FormularioDictadoFlash");
            }
            else
            {
                return RedirectToAction("FormularioFlash");
            }
        }

        [HttpGet]
        public IActionResult FormularioFlash()
        {
            var userId = HttpContext.Session.GetInt32("Id_Usuario");
            HttpContext.Session.SetString("SecuenciaFinalizada", "false");

            if (userId == null || userId == 0) 
            {
                return RedirectToAction("Inicio", "Inicio");
            }

            var configStr = HttpContext.Session.GetString("ConfFlash");

            ConfFlashModel modelo;

            if (!string.IsNullOrEmpty(configStr))
            {
                try
                {
                    modelo = JsonSerializer.Deserialize<ConfFlashModel>(configStr);
                }
                catch
                {
                    modelo = ObtenerConfiguracionPorDefecto();
                }
            }
            else
            {
                modelo = ObtenerConfiguracionPorDefecto();
            }

            return View(modelo);
        }

        [HttpGet]
        public IActionResult FormularioDictadoFlash()
        {
            var userId = HttpContext.Session.GetInt32("Id_Usuario");

            if (userId == null || userId == 0)
            {
                return RedirectToAction("Inicio", "Inicio");
            }

            var configStr = HttpContext.Session.GetString("ConfFlash");

            ConfFlashModel modelo;

            if (!string.IsNullOrEmpty(configStr))
            {
                try
                {
                    modelo = JsonSerializer.Deserialize<ConfFlashModel>(configStr);
                }
                catch
                {
                    modelo = ObtenerConfiguracionDictadoPorDefecto();
                }
            }
            else
            {
                modelo = ObtenerConfiguracionDictadoPorDefecto();
            }

            return View(modelo);
        }

        private ConfFlashModel ObtenerConfiguracionPorDefecto()
        {
            return new ConfFlashModel
            {
                CantidadEjercicios = 5,
                VelocidadPreguntas = "1.0",
                TiempoMeditacion = 3,
                TipoOperacion = "suma",
                DigitosSuma = "1,2,3,4,5,6,7,8,9",
                DigitosResta = "1,2,3,4,5,6,7,8,9",
                MinDigitos = 1,
                MaxDigitos = 1,
                ColorA = "color1",
                ColorB = "color2",
                ActivarSonido = true,
                ActivarDictado = false
            };
        }

        private ConfFlashModel ObtenerConfiguracionDictadoPorDefecto()
        {
            return new ConfFlashModel
            {
                CantidadEjercicios = 5,
                VelocidadPreguntas = "2.0",
                TiempoMeditacion = 3,
                TipoOperacion = "suma",
                DigitosSuma = "1,2,3,4,5,6,7,8,9",
                DigitosResta = "1,2,3,4,5,6,7,8,9",
                MinDigitos = 1,
                MaxDigitos = 1,
                ColorA = "color1",
                ColorB = "color2",
                ActivarSonido = true,
                ActivarDictado = true
            };
        }


        [HttpGet]
        public IActionResult Concentracion()
        {
            HttpContext.Session.Remove("ResultadoFlash");
            HttpContext.Session.Remove("SecuenciaNumeros");

            var configStr = HttpContext.Session.GetString("ConfFlash");
            if (string.IsNullOrEmpty(configStr))
                return RedirectToAction("FormularioFlash");

            var config = JsonSerializer.Deserialize<ConfFlashModel>(configStr);
            return Concentracion(config);
        }

        [HttpPost]
        public IActionResult Concentracion(ConfFlashModel config)
        {
            HttpContext.Session.SetString("SecuenciaFinalizada", "false");
            config.CantidadEjercicios = Math.Max(1, config.CantidadEjercicios);
            config.TiempoMeditacion = Math.Max(0, config.TiempoMeditacion);

            TempData["CantidadEjercicios"] = config.CantidadEjercicios;
            TempData["MinDigitos"] = config.MinDigitos;
            TempData["MaxDigitos"] = config.MaxDigitos;
            TempData["VelocidadPreguntas"] = config.VelocidadPreguntas;
            TempData["TipoOperacion"] = config.TipoOperacion ?? "suma";
            TempData["TiempoMeditacion"] = config.TiempoMeditacion;
            TempData["ActivarSonido"] = config.ActivarSonido;

            var digitosSuma = (config.DigitosSuma ?? "").Replace("\r", "").Replace("\n", "").Trim();
            var digitosResta = (config.DigitosResta ?? "").Replace("\r", "").Replace("\n", "").Trim();

            TempData["DigitosSuma"] = digitosSuma;
            TempData["DigitosResta"] = digitosResta;

            var tipoOperacion = config.TipoOperacion ?? "suma";
            var cantidad = config.CantidadEjercicios;
            var minDig = config.MinDigitos;
            var maxDig = config.MaxDigitos;

            var digitosValidos = new List<string>();
            if (tipoOperacion == "suma" || tipoOperacion == "ambos")
                digitosValidos.AddRange(digitosSuma.Split(',').Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)));
            if (tipoOperacion == "resta" || tipoOperacion == "ambos")
                digitosValidos.AddRange(digitosResta.Split(',').Select(x => x.Trim()).Where(x => !string.IsNullOrEmpty(x)));

            // Determinar si es un caso de un solo dígito permitido (sin importar minDig y maxDig)
            bool esUnSoloDigito = digitosValidos.Distinct().Count() == 1;
            char? digitoUnico = esUnSoloDigito ? digitosValidos[0][0] : null;

            var rand = new Random();
            var numeros = new List<int>();
            var secuencia = new List<string>();

            // Detectar si hay restas
            bool incluyeResta = tipoOperacion == "resta" || tipoOperacion == "ambos";

            //aqui esta el error inicio

            string primerNumeroTexto;
            int minDigPrimerNumero = minDig;
            int maxDigPrimerNumero = maxDig;
            int colchonNecesario = 0;

            if (tipoOperacion == "resta" || tipoOperacion == "ambos")
            {
                // Calculamos el valor máximo posible de un substraendo (ej. si maxDig es 2, esto da 99)
                int maxValorSubstraendo = int.Parse(new string('9', maxDig));

                if (tipoOperacion == "resta")
                {
                    // Para resta pura, calculamos un colchón dinámico.
                    colchonNecesario = (cantidad - 1) * (int)(maxValorSubstraendo * 0.75);

                    // Verificamos cuántos dígitos necesita como mínimo ese colchón
                    int minDigitosRequeridos = colchonNecesario > 0 ? colchonNecesario.ToString().Length : minDig;

                    // Ajustamos los límites iniciales
                    minDigPrimerNumero = Math.Max(minDig, minDigitosRequeridos);
                    maxDigPrimerNumero = Math.Max(maxDig, minDigitosRequeridos + 1);
                }
                else
                {
                    // En 'ambos' las sumas oxigenan la cuenta, solo subimos el techo un poco
                    maxDigPrimerNumero = Math.Min(maxDig + 2, 9);
                }
            }

            int acumulado = 0;
            int intentosInicio = 0;

            // Bucle para garantizar que el primer número sea lo suficientemente grande
            do
            {
                if (esUnSoloDigito)
                {
                    primerNumeroTexto = GenerarNumeroAleatorioCompleto(minDigPrimerNumero, maxDigPrimerNumero);
                }
                else
                {
                    primerNumeroTexto = GenerarNumero(digitosValidos, minDigPrimerNumero, maxDigPrimerNumero);
                }

                acumulado = int.Parse(primerNumeroTexto);
                intentosInicio++;

                // Mecanismo de seguridad anti-bloqueo: 
                if (intentosInicio > 50 && tipoOperacion == "resta")
                {
                    maxDigPrimerNumero = Math.Min(maxDigPrimerNumero + 1, 9);
                    minDigPrimerNumero = Math.Min(minDigPrimerNumero + 1, 9);
                    intentosInicio = 0;
                }

            } while (tipoOperacion == "resta" && acumulado < colchonNecesario);

            numeros.Add(acumulado);
            secuencia.Add(acumulado.ToString());

            //hasta aqui el error de resta

            // Generar los siguientes con operaciones
            for (int i = 1; i < cantidad; i++)
            {
                string operador = tipoOperacion switch
                {
                    "suma" => "+",
                    "resta" => "-",
                    "ambos" => rand.Next(2) == 0 ? "+" : "-",
                    _ => "+"
                };

                int intento = 0;
                string nuevoTexto;
                int nuevoNumero;

                do
                {
                    // Para números siguientes, usar el comportamiento especial si es un solo dígito
                    if (esUnSoloDigito)
                    {
                        int longitud = rand.Next(minDig, maxDig + 1);
                        nuevoTexto = new string(digitoUnico.Value, longitud);
                    }
                    else
                    {
                        nuevoTexto = GenerarNumero(digitosValidos, minDig, maxDig);
                    }

                    nuevoNumero = int.Parse(nuevoTexto);
                    intento++;
                    if (intento > 1000)
                    {
                        nuevoNumero = 0;
                        break;
                    }
                } while (operador == "-" && acumulado - nuevoNumero < 0);

                if (operador == "+")
                    acumulado += nuevoNumero;
                else
                    acumulado -= nuevoNumero;

                numeros.Add(operador == "-" ? -nuevoNumero : nuevoNumero);
                secuencia.Add($"{operador} {nuevoNumero}");
            }

            var modelo = new RFlashModel
            {
                OperacionTexto = string.Join(" ", secuencia),
                RespuestaCorrecta = acumulado,
                RespuestaUsuario = 0,
                Respondido = false
            };

            HttpContext.Session.SetString("SecuenciaNumeros", JsonSerializer.Serialize(numeros));
            HttpContext.Session.SetString("ResultadoFlash", JsonSerializer.Serialize(modelo));

            // Pasar datos a vista para temporizador
            ViewBag.TiempoMeditacion = config.TiempoMeditacion;
            ViewBag.VelocidadPreguntas = config.VelocidadPreguntas;

            HttpContext.Session.SetString("ConfFlash", JsonSerializer.Serialize(config));

            return View();
        }

        private string GenerarNumeroAleatorioCompleto(int minDig, int maxDig)
        {
            var random = new Random();
            for (int intento = 0; intento < 1000; intento++)
            {
                int longitud = random.Next(minDig, maxDig + 1);
                var numero = new char[longitud];

                for (int i = 0; i < longitud; i++)
                {
                    numero[i] = (i == 0) ?
                        random.Next(1, 10).ToString()[0] : // Primer dígito 1-9
                        random.Next(0, 10).ToString()[0];  // Dígitos siguientes 0-9
                }

                string numeroStr = new string(numero);
                return numeroStr;
            }
            return "1";
        }


        [HttpGet]
        public IActionResult EjercicioFlash()
        {
            if (HttpContext.Session.GetString("SecuenciaFinalizada") == "true"){
                return RedirectToAction("RespuestaFlash");
            }
            HttpContext.Session.SetString("SecuenciaFinalizada", "true");
            var numerosJson = HttpContext.Session.GetString("SecuenciaNumeros");
            var numeros = string.IsNullOrEmpty(numerosJson)
                ? new List<int>()
                : JsonSerializer.Deserialize<List<int>>(numerosJson);

            var configStr = HttpContext.Session.GetString("ConfFlash");
            var config = string.IsNullOrEmpty(configStr)
                ? new ConfFlashModel()
                : JsonSerializer.Deserialize<ConfFlashModel>(configStr);

            var velocidad = TempData["VelocidadPreguntas"]?.ToString() ?? "1.0";
            var total = numeros.Count;

            //colores
            ViewBag.ColorA = config.ColorA;
            ViewBag.ColorB = config.ColorB;

            //Dictado
            ViewBag.ActivarDictado = config.ActivarDictado;
            //Mostrar numeros
            ViewBag.MostrarNumeros = config.MostrarNumeros;

            ViewBag.Velocidad = float.Parse(velocidad, System.Globalization.CultureInfo.InvariantCulture);
            ViewBag.TotalEjercicios = total;
            ViewBag.ActivarSonido = config.ActivarSonido;
            ViewBag.Secuencia = JsonSerializer.Serialize(numeros);

            return View();
        }


        private string GenerarNumero(List<string> digitosPermitidos, int minDig, int maxDig, bool esPrimerNumero = false, bool esUnSoloDigito = false, char? digitoUnico = null)
        {
            var random = new Random();

            
            if (esUnSoloDigito && !esPrimerNumero && digitoUnico.HasValue)
            {
                int longitud = random.Next(minDig, maxDig + 1);
                return new string(digitoUnico.Value, longitud);
            }

            // Comportamiento normal
            for (int intento = 0; intento < 1000; intento++)
            {
                int longitud = random.Next(minDig, maxDig + 1);
                var numero = new char[longitud];

                for (int i = 0; i < longitud; i++)
                {
                    numero[i] = digitosPermitidos[random.Next(digitosPermitidos.Count)][0];
                }

                string numeroStr = new string(numero);
                if (!numeroStr.StartsWith("0"))
                    return numeroStr;
            }

            return "1";
        }

        [HttpGet]
        public IActionResult RespuestaFlash()
        {
            // Marcar la secuencia como finalizada
            HttpContext.Session.SetString("SecuenciaFinalizada", "true");
            TempData.Keep();
            return View();
        }

        [HttpPost]
        public IActionResult ResultadoFlash(string respuestaUsuario)
        {
            var userId = HttpContext.Session.GetInt32("Id_Usuario");
            if (userId == null || userId == 0)
            {
                return RedirectToAction("Inicio", "Inicio");
            }

            // Leer el modelo desde Session
            var resultadoJson = HttpContext.Session.GetString("ResultadoFlash");
            var resultado = string.IsNullOrEmpty(resultadoJson)
                ? new RFlashModel()
                : JsonSerializer.Deserialize<RFlashModel>(resultadoJson);

            // Evaluar respuesta del usuario
            if (string.IsNullOrWhiteSpace(respuestaUsuario))
            {
                resultado.Respondido = false;
                resultado.RespuestaUsuario = -1;
            }
            else
            {
                resultado.Respondido = true;
                resultado.RespuestaUsuario = int.TryParse(respuestaUsuario, out var valor) ? valor : -1;
            }

            // Evaluar si fue correcta
            bool fueCorrecta = resultado.Respondido && resultado.RespuestaUsuario == resultado.RespuestaCorrecta;

            // Obtener historial desde Session
            var historialStr = HttpContext.Session.GetString("HistorialFlash");
            var sesiones = string.IsNullOrEmpty(historialStr)
                ? new List<SesionFlashModel>()
                : JsonSerializer.Deserialize<List<SesionFlashModel>>(historialStr);

            // Agregar esta sesión
            //int cantidad = resultado?.OperacionTexto?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 2 + 1 ?? 1;

            var numerosStr = HttpContext.Session.GetString("SecuenciaNumeros");
            var numerosList = string.IsNullOrEmpty(numerosStr)
                ? new List<int>()
                : JsonSerializer.Deserialize<List<int>>(numerosStr);

            int cantidad = numerosList.Count;



            sesiones.Add(new SesionFlashModel
            {
                TotalEjercicios = cantidad,
                FueCorrecta = fueCorrecta
            });


            // Guardar de nuevo en Session
            HttpContext.Session.SetString("HistorialFlash", JsonSerializer.Serialize(sesiones));
            HttpContext.Session.SetString("ResultadoFlash", JsonSerializer.Serialize(resultado));


            // Guardar en base de datos

            var configStr = HttpContext.Session.GetString("ConfFlash");

            ConfFlashModel modelo;

            if (!string.IsNullOrEmpty(configStr))
            {
                try
                {
                    modelo = JsonSerializer.Deserialize<ConfFlashModel>(configStr);
                }
                catch
                {
                    modelo = ObtenerConfiguracionPorDefecto();
                }
            }
            else
            {
                modelo = ObtenerConfiguracionPorDefecto();
            }

            //tipo prueba
            string tipoPrueba;

            if (modelo.ModoFlash != null && modelo.ModoFlash.Contains("ictado")) 
            {
                tipoPrueba = "Dictado Flash";
            }
            else 
            {
                tipoPrueba = "Números Flash";
            }

            TimeSpan tiempo;
            if (double.TryParse(modelo.VelocidadPreguntas, out double velocidadSegundos))
            {
                tiempo = TimeSpan.FromSeconds(velocidadSegundos);
            }
            else
            {
                tiempo = TimeSpan.FromSeconds(1.0);
            }

            int totalSesiones = sesiones.Count;
            int correctas = sesiones.Count(s => s.FueCorrecta);
            int incorrectas = totalSesiones - correctas;
            int porcentajeGlobal = totalSesiones > 0 ? (int)((double)correctas / totalSesiones * 100) : 0;

            string jsonConfiguracion = JsonSerializer.Serialize(modelo);

            PruebasDBModel results = new PruebasDBModel
            {
                Id_Usuario = userId.Value,
                Total_Preguntas = 1,
                Tiempo = tiempo * modelo.CantidadEjercicios,
                Respuestas_Correctas = fueCorrecta ? 1 : 0,
                Fecha = DateTime.Now,
                ExperienciaAdquirida = porcentajeGlobal,
                Tipo_Prueba = tipoPrueba,
                Configuracion = jsonConfiguracion,
            };

            bool InsertarPrueba = _pruebasDBService.GuardarPrueba(results);

            return View("ResultadoFlash", resultado);
        }


        [HttpPost]
        public IActionResult FinalizarDesdeEjercicio()
        {
            var resultadoJson = HttpContext.Session.GetString("ResultadoFlash");
            var resultado = string.IsNullOrEmpty(resultadoJson)
                ? new RFlashModel()
                : JsonSerializer.Deserialize<RFlashModel>(resultadoJson);

            resultado.Respondido = false;
            resultado.RespuestaUsuario = -1;

            // Guardar como incorrecta
            var historialStr = HttpContext.Session.GetString("HistorialFlash");
            var sesiones = string.IsNullOrEmpty(historialStr)
                ? new List<SesionFlashModel>()
                : JsonSerializer.Deserialize<List<SesionFlashModel>>(historialStr);

            //int cantidad = resultado?.OperacionTexto?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 2 + 1 ?? 1;
            var numerosStr = HttpContext.Session.GetString("SecuenciaNumeros");
            var numerosList = string.IsNullOrEmpty(numerosStr)
                ? new List<int>()
                : JsonSerializer.Deserialize<List<int>>(numerosStr);

            int cantidad = numerosList.Count;



            sesiones.Add(new SesionFlashModel
            {
                TotalEjercicios = cantidad,
                FueCorrecta = false
            });

            HttpContext.Session.SetString("ResultadoFlash", JsonSerializer.Serialize(resultado));
            HttpContext.Session.SetString("HistorialFlash", JsonSerializer.Serialize(sesiones));

            return View("ResultadoFlash", resultado);
        }


    }
}
