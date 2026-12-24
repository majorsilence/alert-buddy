// Peak level is capped at 0.5 of full scale, about -6 dBFS (PLAN.md section 8.8). 16-bit mono PCM WAV, 22.05 kHz.
const int Rate = 22050;
const double Peak = 0.5;

var outDir = args.Length > 0 ? args[0] : "sounds";
Directory.CreateDirectory (outDir);

Write ("boop", Boop (1.0));
Write ("warning", Warning (1.0));
Write ("alarm", Alarm ());
Write ("allclear", AllClear ());
Write ("cheer", Cheer ());
Write ("practice", Warning (1.0), Peak * 0.4);
Write ("code3", Code3 ());
Write ("marchtime", MarchTime ());
Write ("continuous", Continuous ());
Write ("voice", VoiceChime ());
Write ("bell", Bell ());
Write ("smoke", SmokeAlarm ());
Write ("siren", Siren ());
Write ("buzzer", Buzzer ());

void Write (string name, double[] samples, double peak = Peak)
{
    var max = samples.Max (Math.Abs);
    var scale = max == 0 ? 0 : peak / max;
    var path = Path.Combine (outDir, name + ".wav");
    using var file = File.Create (path);
    using var w = new BinaryWriter (file);
    var bytes = samples.Length * 2;
    w.Write ("RIFF"u8.ToArray ());
    w.Write (36 + bytes);
    w.Write ("WAVEfmt "u8.ToArray ());
    w.Write (16);
    w.Write ((short)1);
    w.Write ((short)1);
    w.Write (Rate);
    w.Write (Rate * 2);
    w.Write ((short)2);
    w.Write ((short)16);
    w.Write ("data"u8.ToArray ());
    w.Write (bytes);
    foreach (var s in samples)
        w.Write ((short)Math.Round (s * scale * short.MaxValue));
    Console.WriteLine ($"{path}  {samples.Length / (double)Rate:0.00}s");
}

// A note with a soft attack and an exponential decay, so nothing clicks.
double[] Note (double hz, double seconds, double decay = 5)
{
    var n = (int)(seconds * Rate);
    var data = new double[n];
    for (var i = 0; i < n; i++) {
        var t = i / (double)Rate;
        var attack = Math.Min (1, t / 0.008);
        var tail = Math.Min (1, (seconds - t) / 0.02);
        data[i] = Math.Sin (2 * Math.PI * hz * t) * attack * tail * Math.Exp (-decay * t / seconds);
    }
    return data;
}

double[] Join (params double[][] parts) => parts.SelectMany (p => p).ToArray ();
double[] Silence (double seconds) => new double[(int)(seconds * Rate)];

double[] Boop (double level) => Note (330, 0.12, 6).Select (s => s * level).ToArray ();

double[] Warning (double level) => Join (Note (523.25, 0.16), Silence (0.03), Note (659.25, 0.26)).Select (s => s * level).ToArray ();

double[] AllClear () => Join (Note (523.25, 0.16), Note (659.25, 0.16), Note (783.99, 0.36));

double[] Cheer () => Join (Note (523.25, 0.09), Note (659.25, 0.09), Note (783.99, 0.09), Note (1046.5, 0.3));

// One rising "whoop" that fades in and out, so the loop has a breath between whoops and is firm, not harsh.
double[] Alarm ()
{
    const double seconds = 1.1;
    var n = (int)(seconds * Rate);
    var data = new double[n];
    var phase = 0.0;
    for (var i = 0; i < n; i++) {
        var t = i / (double)Rate;
        var progress = t / seconds;
        var hz = 520 + 480 * progress * progress;
        phase += 2 * Math.PI * hz / Rate;
        var envelope = Math.Min (1, t / 0.05) * Math.Min (1, (seconds - t) / 0.12);
        data[i] = (Math.Sin (phase) + 0.3 * Math.Sin (2 * phase)) * envelope;
    }
    return data;
}

// A steady tone, ramped over 5 ms at each end so a burst does not click. The overtones are what make it a horn on a wall and not a test tone.
double[] Tone (double hz, double seconds, params double[] overtones)
{
    var n = (int)(seconds * Rate);
    var data = new double[n];
    for (var i = 0; i < n; i++) {
        var t = i / (double)Rate;
        var ramp = Math.Min (Math.Min (1, t / 0.005), Math.Min (1, (seconds - t) / 0.005));
        var sample = Math.Sin (2 * Math.PI * hz * t);
        for (var k = 0; k < overtones.Length; k++)
            sample += overtones[k] * Math.Sin (2 * Math.PI * hz * (k + 2) * t);
        data[i] = sample * ramp;
    }
    return data;
}

double[] Beep (double hz, double seconds) => Drive (Tone (hz, seconds, 0.45, 0.4, 0.2, 0.15), 1.2);

// Rounds off the tallest peaks, as a horn driven hard does. Overtones add tall narrow peaks, and since the level is capped by the peak they would
// otherwise make a sound quieter: an alarm must not lose loudness to a nicer timbre.
double[] Drive (double[] samples, double amount)
{
    var max = samples.Max (Math.Abs);
    return samples.Select (s => Math.Tanh (amount * s / max)).ToArray ();
}

// Code 3, the temporal-3 pattern (ISO 8201): three 0.5 s tones with 0.5 s gaps, then a 1.5 s rest. One cycle, looped.
double[] Code3 ()
{
    var burst = Join (Beep (800, 0.5), Silence (0.5));
    return Join (burst, burst, burst, Silence (1.0));
}

// March time: 120 beats a minute, each a 0.25 s tone and a 0.25 s gap. Two seconds, looped.
double[] MarchTime ()
{
    var beat = Join (Beep (800, 0.25), Silence (0.25));
    return Join (beat, beat, beat, beat);
}

// Continuous: a whole number of cycles (600 Hz for one second), so the loop point is seamless.
double[] Continuous ()
{
    var data = new double[Rate];
    for (var i = 0; i < Rate; i++)
        data[i] = Math.Sin (2 * Math.PI * 600 * i / (double)Rate);
    return data;
}

// The two-note attention chime that opens a voice evacuation message; the spoken words come from the device's voice. Then a rest, looped.
double[] VoiceChime () => Join (Drive (Join (Chime (880, 0.45), Chime (659.25, 0.7)), 0.8), Silence (0.4));

// A struck chime bar: the note, and a bright overtone that dies away first.
double[] Chime (double hz, double seconds)
    => Note (hz, seconds, 3).Zip (Note (hz * 2, seconds, 5), Note (hz * 4, seconds, 14)).Select (p => p.First + 0.25 * p.Second + 0.3 * p.Third).ToArray ();

// A bell struck again and again, as a fire bell is: a metal bell's partials are not whole multiples of one note, which is what makes it
// ring rather than hum, and two of them a hair apart beat against each other, which is the shimmer. Each strike starts with the clack of the
// hammer and rings for about a second, so the strikes overlap, and the tail of the last one wraps round into the start of the loop so the
// join cannot be heard. The test board's hammer is drawn at this rate (BoardMotion.BellStrikeSeconds).
double[] Bell ()
{
    const double strikeEvery = 0.28, loopSeconds = 1.68, ring = 1.3, root = 760;
    (double Ratio, double Level, double Decay)[] partials = [(0.5, 0.35, 2.5), (1.0, 0.7, 3.5), (1.006, 0.5, 3.5), (1.183, 0.6, 4.5), (1.506, 0.45, 5.5), (2.0, 0.5, 6.5), (2.514, 0.3, 8), (2.662, 0.25, 8.5), (3.011, 0.2, 10), (4.166, 0.12, 14)];

    var n = (int)(loopSeconds * Rate);
    var data = new double[n];
    for (var strike = 0; strike * strikeEvery < loopSeconds - 1e-9; strike++) {
        var start = (int)(strike * strikeEvery * Rate);
        var length = (int)(ring * Rate);
        var clack = new Random (7);        // seeded, so generating the files again gives the same files
        for (var i = 0; i < length; i++) {
            var t = i / (double)Rate;
            var attack = Math.Min (1, t / 0.002);
            var tail = Math.Min (1, (ring - t) / 0.05);
            var sample = (clack.NextDouble () * 2 - 1) * 0.8 * Math.Exp (-220 * t);
            foreach (var (ratio, level, decay) in partials)
                sample += level * Math.Sin (2 * Math.PI * root * ratio * t) * Math.Exp (-decay * t);
            data[(start + i) % n] += sample * attack * tail;
        }
    }
    return Drive (data, 1.2);
}

// A home smoke alarm: the same three-and-a-rest pattern as Code 3, at the high pitch of its little piezo disc.
double[] SmokeAlarm ()
{
    var burst = Join (Tone (3100, 0.5, 0.12), Silence (0.5));
    return Join (burst, burst, burst, Silence (1.0));
}

// An outdoor siren: a spinning rotor, so the pitch slides up as it speeds up and down as it slows, and it is louder when fast. The pitch
// averages a whole number of cycles over the loop, so the join cannot be heard.
double[] Siren ()
{
    const double seconds = 6, middle = 620, swing = 260;
    var n = (int)(seconds * Rate);
    var data = new double[n];
    for (var i = 0; i < n; i++) {
        var t = i / (double)Rate;
        var turn = 2 * Math.PI * t / seconds;
        var phase = 2 * Math.PI * middle * t - swing * seconds * Math.Sin (turn);
        var speed = 0.5 - 0.5 * Math.Cos (turn);
        data[i] = (0.55 + 0.45 * speed) * (Math.Sin (phase) + 0.45 * Math.Sin (2 * phase) + 0.3 * Math.Sin (3 * phase) + 0.15 * Math.Sin (4 * phase));
    }
    return data;
}

// A buzzer: odd overtones, as a vibrating plate makes, shivering at 30 a second. On for 0.6 s, off for 0.4 s, looped.
double[] Buzzer ()
{
    var buzz = Tone (240, 0.6, 0, 0.6, 0, 0.45, 0, 0.35, 0, 0.25, 0, 0.18);
    for (var i = 0; i < buzz.Length; i++)
        buzz[i] *= 0.8 + 0.2 * Math.Sin (2 * Math.PI * 30 * i / Rate);
    return Join (buzz, Silence (0.4));
}
