using System;
using System.Collections.Generic;
using System.Linq;
using YachtDice.Client.Logic.Logging;

namespace YachtDice.Client.Logic.Authentication
{
    /// <summary>
    /// Finds the field that the player forgot to fill, so the window can name it without calling the server.
    /// </summary>
    public static class RequiredFieldFinder
    {
        /// <summary>
        /// Finds the first empty field.
        /// </summary>
        /// <param name="fields">Fields of the form, in the order in which the player sees them.</param>
        /// <returns>The first empty field, or <see cref="AccountField.None"/> if all of them have text.</returns>
        /// <exception cref="ArgumentNullException">The list of fields is null.</exception>
        public static AccountField FindFirstEmpty(IEnumerable<RequiredField> fields)
        {
            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields), LogMessages.NullFieldsMessage);
            }

            return fields
                .Where(field => field.IsEmpty)
                .Select(field => field.Kind)
                .DefaultIfEmpty(AccountField.None)
                .First();
        }
    }
}
