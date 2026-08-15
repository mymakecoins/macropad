import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'providers/v3_connection_provider.dart';
import 'providers/connection_provider.dart';
import 'providers/profile_provider.dart';
import 'services/settings_service.dart';
import 'screens/home_screen.dart';
import 'screens/welcome_screen.dart';
import 'package:shared_preferences/shared_preferences.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  
  // Verificar se é primeira execução
  final prefs = await SharedPreferences.getInstance();
  final isFirstRun = prefs.getBool('first_run') ?? true;
  
  runApp(MacroPadApp(isFirstRun: isFirstRun));
}

class MacroPadApp extends StatelessWidget {
  final bool isFirstRun;
  
  const MacroPadApp({super.key, this.isFirstRun = false});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => ConnectionProvider()),
        ChangeNotifierProvider(create: (_) => V3ConnectionProvider()),
        ChangeNotifierProvider(create: (_) => ProfileProvider()),
        ChangeNotifierProvider(create: (_) => SettingsService()),
      ],
      child: Consumer<SettingsService>(
        builder: (context, settingsService, _) {
          return MaterialApp(
            title: 'Macro Pad Virtual',
            debugShowCheckedModeBanner: false,
            theme: ThemeData(
              useMaterial3: true,
              colorScheme: ColorScheme.fromSeed(
                seedColor: Colors.deepPurple,
                brightness: Brightness.light,
              ),
            ),
            darkTheme: ThemeData(
              useMaterial3: true,
              colorScheme: ColorScheme.fromSeed(
                seedColor: Colors.deepPurple,
                brightness: Brightness.dark,
              ),
            ),
            themeMode: settingsService.themeMode,
            home: isFirstRun ? const WelcomeScreen() : const HomeScreen(),
          );
        },
      ),
    );
  }
}

