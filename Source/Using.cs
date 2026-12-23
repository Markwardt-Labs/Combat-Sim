global using System.Collections.Concurrent;
global using System.Diagnostics;
global using System.Diagnostics.CodeAnalysis;
global using System.Net;
global using System.Net.Sockets;
global using System.Reflection;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;
global using Google.Protobuf;
global using Godot;
global using Markwardt.CombatSim.Protocol;
global using Markwardt.GodotServices;
global using Microsoft.Extensions.DependencyInjection;
global using Environment = System.Environment;
global using RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator;
global using FileAccess = Godot.FileAccess;

#if DEBUG
global using Chickensoft.GoDotTest;
global using Shouldly;
#endif
