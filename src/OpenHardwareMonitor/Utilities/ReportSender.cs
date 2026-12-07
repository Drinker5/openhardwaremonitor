/*

  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace OpenHardwareMonitor.Utilities {
  internal static class ReportSender {
    private static readonly HttpClient client = new HttpClient(new HttpClientHandler {
      UseCookies = false
    }) {
      Timeout = TimeSpan.FromSeconds(5)
    };

    public static void Send(string type, string report, string comment, string email) {
      Version version = typeof(ReportSender).Assembly.GetName().Version;
      string formData =
        "type=" + type + "&" +
        "version=" + HttpUtility.UrlEncode(version.ToString()) + "&" +
        "report=" + HttpUtility.UrlEncode(report) + "&" +
        "comment=" + HttpUtility.UrlEncode(comment) + "&" +
        "email=" + HttpUtility.UrlEncode(email);

      using (var content = new ByteArrayContent(Encoding.UTF8.GetBytes(formData))) {
        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
        using (HttpResponseMessage response = client.PostAsync(
          "http://openhardwaremonitor.org/report.php", content).GetAwaiter().GetResult()) {
          response.EnsureSuccessStatusCode();
        }
      }
    }
  }
}
