namespace AzurePatterns.Lockcode
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Web.Script.Serialization;

    public sealed class AdbDevice
    {
        public string Serial { get; set; }
        public string State { get; set; }
        public string Message { get; set; }
        public IDictionary<string, string> Attributes { get; set; }
    }

    public sealed class AdbBridgeClient
    {
        private readonly string executablePath;

        public AdbBridgeClient(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                throw new ArgumentException("An adb-bridge executable path is required.", "executablePath");
            }

            this.executablePath = executablePath;
        }

        public IList<AdbDevice> GetDevices()
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = this.executablePath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    throw new InvalidOperationException("Could not start the adb-bridge process.");
                }

                process.StandardInput.WriteLine("{\"op\":\"status\"}");
                process.StandardInput.Close();

                var output = process.StandardOutput.ReadToEnd();
                var errorOutput = process.StandardError.ReadToEnd();
                process.WaitForExit();
                return ParseResponse(output, errorOutput, process.ExitCode);
            }
        }

        private static IList<AdbDevice> ParseResponse(string output, string errorOutput, int exitCode)
        {
            var serializer = new JavaScriptSerializer();
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length != 1)
            {
                throw new InvalidDataException("Expected exactly one adb-bridge response line.");
            }

            var response = serializer.DeserializeObject(lines[0]) as IDictionary<string, object>;
            if (response == null)
            {
                throw new InvalidDataException("The adb-bridge response must be a JSON object.");
            }

            object okValue;
            if (!response.TryGetValue("ok", out okValue) || !Convert.ToBoolean(okValue))
            {
                object errorValue;
                var message = response.TryGetValue("error", out errorValue) ? Convert.ToString(errorValue) : "unknown bridge error";
                throw new InvalidOperationException("ADB status request failed: " + message);
            }

            if (exitCode != 0)
            {
                throw new InvalidOperationException("adb-bridge exited with code " + exitCode + ": " + errorOutput);
            }

            object devicesValue;
            var rawDevices = response.TryGetValue("devices", out devicesValue) ? devicesValue as object[] : null;
            if (rawDevices == null)
            {
                throw new InvalidDataException("The adb-bridge response is missing its devices array.");
            }

            var devices = new List<AdbDevice>();
            foreach (var rawDevice in rawDevices)
            {
                var values = rawDevice as IDictionary<string, object>;
                if (values == null)
                {
                    throw new InvalidDataException("The adb-bridge devices array contains a non-object item.");
                }

                object serial;
                object state;
                object message;
                object attributes;
                values.TryGetValue("serial", out serial);
                values.TryGetValue("state", out state);
                values.TryGetValue("message", out message);
                values.TryGetValue("attributes", out attributes);
                if (string.IsNullOrEmpty(Convert.ToString(serial)) || string.IsNullOrEmpty(Convert.ToString(state)))
                {
                    throw new InvalidDataException("An adb-bridge device is missing its serial or state.");
                }

                var device = new AdbDevice
                {
                    Serial = Convert.ToString(serial),
                    State = Convert.ToString(state),
                    Message = Convert.ToString(message),
                    Attributes = new Dictionary<string, string>()
                };
                var rawAttributes = attributes as IDictionary<string, object>;
                if (rawAttributes != null)
                {
                    foreach (var attribute in rawAttributes)
                    {
                        device.Attributes.Add(attribute.Key, Convert.ToString(attribute.Value));
                    }
                }

                devices.Add(device);
            }

            return devices;
        }
    }
}
