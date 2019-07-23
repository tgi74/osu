using System;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using osu.Server.Multiplayer.Helpers;
using osu.Server.Multiplayer.Middlewares;

namespace osu.Server.Multiplayer
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            //services.AddMvc().SetCompatibilityVersion(CompatibilityVersion.Version_2_2);
            addWebSocketManager(services);
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IHostingEnvironment env, IServiceProvider serviceProvider)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            /*else
            {
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }*/

            //app.UseHttpsRedirection();
            app.UseWebSockets();
            app.Map("/connect/lazer", appBuilder => appBuilder.UseMiddleware<WebSocketManagerMiddleware>(serviceProvider.GetService<ClientWebsocketHandler>()));
            //app.UseMvc();
        }

        private IServiceCollection addWebSocketManager(IServiceCollection services)
        {
            services.AddTransient<WebSocketConnectionManager>();

            var exportedTypes = Assembly.GetEntryAssembly()?.ExportedTypes;

            if (exportedTypes == null)
                return services;

            foreach (var type in exportedTypes)
            {
                if (type.GetTypeInfo().BaseType == typeof(WebSocketHandler))
                {
                    services.AddSingleton(type);
                }
            }

            return services;
        }
    }
}
