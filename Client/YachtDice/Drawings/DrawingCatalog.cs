using System;
using System.Windows;
using System.Windows.Media;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Drawings
{
    /// <summary>
    /// Drawings that several windows share, such as the avatars and the dice. It owns its resource dictionary, so
    /// the drawings are not lost when the theme changes.
    /// </summary>
    internal sealed class DrawingCatalog
    {
        private readonly ResourceDictionary _drawings;

        /// <summary>
        /// Loads the resource dictionary of the drawings.
        /// </summary>
        /// <param name="source">Path of the dictionary inside the application.</param>
        /// <exception cref="ArgumentNullException">The path is null.</exception>
        public DrawingCatalog(string source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), LogMessages.NullSourceMessage);
            }

            _drawings = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
        }

        /// <summary>
        /// Gets a drawing by its key.
        /// </summary>
        /// <param name="drawingKey">Key of the drawing.</param>
        /// <param name="fallbackKey">Key of the drawing to use when the first one does not exist.</param>
        /// <returns>The drawing.</returns>
        public ImageSource Get(string drawingKey, string fallbackKey)
        {
            string foundKey = _drawings.Contains(drawingKey) ? drawingKey : fallbackKey;

            return (ImageSource)_drawings[foundKey];
        }
    }
}
