# Ærakon Voice Commander (ÆVC) v1.0 🎙️

Esta aplicación permite ejecutar macros de teclado mediante comandos de voz 100% offline.

### 🛠️ Configuración Necesaria

Para que el reconocimiento de voz funcione, necesitas descargar un modelo de lenguaje de Vosk:

1. Ve a: [https://alphacephei.com/vosk/models](https://alphacephei.com/vosk/models)
2. Descarga un modelo (ejemplo: `vosk-model-small-es-0.42` para español).
3. Descomprime el contenido en una carpeta llamada `model` en el directorio raíz de la aplicación (donde esté el ejecutable).
4. La estructura debe ser: `AEVCApp/model/am/...`, `AEVCApp/model/conf/...`, etc.

### 🕹️ Cómo crear comandos

1. **Voice Trigger**: La frase que ÆVC escuchará (ej: "tren de aterrizaje").
2. **Keyboard Macro**: Las teclas a pulsar separadas por '+' (ej: "LCTRL+G").
3. **Execution Delay**: Tiempo de espera antes de pulsar las teclas (en milisegundos).
4. **Voice Feedback**: Lo que ÆVC dirá por los altavoces tras ejecutar el comando.

---
*Prototipo Premium por Ærakon / SynCore Suite*
